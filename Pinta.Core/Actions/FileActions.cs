// 
// FileActions.cs
//  
// Author:
//       Jonathan Pobst <monkey@jpobst.com>
// 
// Copyright (c) 2010 Jonathan Pobst
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using System;
using System.Linq;
using System.Threading.Tasks;

namespace Pinta.Core;

public sealed class FileActions
{
	public Command New { get; }
	public Command NewScreenshot { get; }
	public Command Open { get; }
	public Command Close { get; }
	public Command Save { get; }
	public Command SaveAs { get; }

	/// <summary>
	/// Impasto: Save As with the project format (OpenRaster) already chosen, so that the format
	/// that keeps layers, masks, text, shapes and effect nodes editable is discoverable without
	/// knowing what ".ora" is.
	/// </summary>
	public Command SaveAsProject { get; }
	public Command Print { get; }

	/// <summary>Added to the File menu by the update checker when a newer release is available.</summary>
	public Command UpdateImpasto { get; }

	/// <summary>Added to the File menu instead of <see cref="UpdateImpasto"/> when the latest release couldn't be looked up.</summary>
	public Command CheckForUpdates { get; }

	// Empty until ShowUpdateCommand() is called; GTK doesn't render empty sections.
	private readonly Gio.Menu update_section = Gio.Menu.New ();

	/// <summary>
	/// Reveals "Update Impasto..." in the File menu, or "Check for Updates..." when
	/// it's unknown whether a newer release exists.
	/// </summary>
	public void ShowUpdateCommand (bool updateAvailable)
	{
		if (update_section.GetNItems () > 0)
			return;

		Command command = updateAvailable ? UpdateImpasto : CheckForUpdates;
		update_section.AppendItem (command.CreateMenuItem ());
	}

	/// <summary>Removes whichever update item <see cref="ShowUpdateCommand"/> revealed.</summary>
	public void HideUpdateCommand ()
		=> update_section.RemoveAll ();

	/// <summary>Submenu populated with recently-opened files by the GUI layer.</summary>
	public Gio.Menu OpenRecentMenu { get; } = Gio.Menu.New ();

	public event EventHandler<ModifyCompressionEventArgs>? ModifyCompression;

	/// <remarks>
	/// The returned value is
	/// <see langword="true" /> if was save succeeded
	/// and
	/// <see langword="false" /> otherwise
	/// </remarks>
	public event AsyncEventHandler<FileActions, DocumentSaveEventArgs>.Returning<bool>? SaveDocument;

	private readonly SystemManager system;
	private readonly AppActions app;
	public FileActions (SystemManager system, AppActions app)
	{
		New = new Command (
			"new",
			Translations.GetString ("New..."),
			null,
			Resources.StandardIcons.DocumentNew,
			shortcuts: ["<Primary>N"]
		) { ShortLabel = Translations.GetString ("New") };

		NewScreenshot = new Command (
			"NewScreenshot",
			Translations.GetString ("New Screenshot..."),
			null,
			Resources.StandardIcons.ViewFullscreen);

		Open = new Command (
			"open",
			Translations.GetString ("Open..."),
			null,
			Resources.StandardIcons.DocumentOpen,
			shortcuts: ["<Primary>O"]
		) { ShortLabel = Translations.GetString ("Open") };

		Close = new Command (
			"close",
			Translations.GetString ("Close"),
			null,
			Resources.StandardIcons.WindowClose,
			shortcuts: ["<Primary>W"]);

		Save = new Command (
			"save",
			Translations.GetString ("Save"),
			null,
			Resources.StandardIcons.DocumentSave,
			shortcuts: ["<Primary>S"]);

		SaveAs = new Command (
			"saveAs",
			Translations.GetString ("Save As..."),
			null,
			Resources.StandardIcons.DocumentSaveAs,
			shortcuts: ["<Primary><Shift>S"]);

		SaveAsProject = new Command (
			"saveAsProject",
			Translations.GetString ("Save as Impasto project (.ora)..."),
			null,
			Resources.StandardIcons.DocumentSaveAs);

		Print = new Command (
			"print",
			Translations.GetString ("Print"),
			null,
			Resources.StandardIcons.DocumentPrint);

		UpdateImpasto = new Command (
			"updateImpasto",
			Translations.GetString ("Update Impasto..."),
			null,
			Resources.StandardIcons.SoftwareUpdateAvailable) {
			ShortLabel = Translations.GetString ("Update Impasto")
		};

		CheckForUpdates = new Command (
			"checkForUpdates",
			Translations.GetString ("Check for Updates..."),
			null,
			Resources.StandardIcons.SoftwareUpdateAvailable) {
			ShortLabel = Translations.GetString ("Check for Updates")
		};

		this.system = system;
		this.app = app;
	}

	public void RegisterActions (Gtk.Application application, Gio.Menu menu)
	{
		bool isMac = system.OperatingSystem == OS.Mac;

		Gio.Menu save_section = Gio.Menu.New ();
		save_section.AppendItem (Save.CreateMenuItem ());
		save_section.AppendItem (SaveAs.CreateMenuItem ());
		save_section.AppendItem (SaveAsProject.CreateMenuItem ());

		Gio.Menu close_section = Gio.Menu.New ();
		close_section.AppendItem (Close.CreateMenuItem ());
		if (!isMac) close_section.AppendItem (app.Exit.CreateMenuItem ()); // This is part of the application menu on macOS

		menu.AppendItem (New.CreateMenuItem ());
		menu.AppendItem (NewScreenshot.CreateMenuItem ());
		menu.AppendItem (Open.CreateMenuItem ());
		menu.AppendSubmenu (Translations.GetString ("Open Recent"), OpenRecentMenu);
		menu.AppendSection (null, save_section);
		menu.AppendSection (null, close_section);

		menu.AppendSection (null, update_section);
#if false
		// Printing is disabled for now until it is fully functional.
		menu.Append (Print.CreateAcceleratedMenuItem (Gdk.Key.P, Gdk.ModifierType.ControlMask));
		menu.AppendSeparator ();
#endif
		application.AddCommands ([
			New,
			NewScreenshot,
			Open,

			Save,
			SaveAs,
			SaveAsProject,

			Close,
			UpdateImpasto,
			CheckForUpdates]);

		if (!isMac)
			application.AddCommand (app.Exit); // This is part of the application menu on macOS
	}

	public void RegisterHandlers () { }

	/// <returns>
	/// <see langword="true"/> if the save succeeded,
	/// <see langword="false"/> otherwise (for example, if it was canceled)
	/// </returns>
	internal async Task<bool> RaiseSaveDocument (Document document, bool saveAs, string? requestedFileType = null)
	{
		if (SaveDocument is null)
			throw new InvalidOperationException ("GUI is not handling Workspace.SaveDocument");

		DocumentSaveEventArgs e = new (document, saveAs, requestedFileType);
		var results = await SaveDocument.InvokeSequential (this, e);
		return results.All (succeeded => succeeded);
	}

	internal int RaiseModifyCompression (int defaultCompression, Gtk.Window parent, bool allowLossless = false)
	{
		ModifyCompressionEventArgs e = new (defaultCompression, parent, allowLossless);
		ModifyCompression?.Invoke (this, e);
		return
			e.Cancel
			? -1
			: e.Quality;
	}
}
