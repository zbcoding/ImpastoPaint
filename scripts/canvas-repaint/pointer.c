/* Moves a nested KWin's pointer through its fake-input protocol. Reads one command per line:
 * "m X Y" moves to a position in logical pixels, "d" and "u" press and release the left button. */
#include <stdio.h>
#include <string.h>
#include <linux/input-event-codes.h>
#include <wayland-client.h>
#include "fake-input.h"

static struct org_kde_kwin_fake_input *input;

static void on_global (void *data, struct wl_registry *registry, uint32_t name, const char *interface, uint32_t version)
{
	if (strcmp (interface, org_kde_kwin_fake_input_interface.name) == 0)
		input = wl_registry_bind (registry, name, &org_kde_kwin_fake_input_interface, 3);
}

static void on_global_remove (void *data, struct wl_registry *registry, uint32_t name) {}

static const struct wl_registry_listener registry_listener = { on_global, on_global_remove };

int main (void)
{
	struct wl_display *display = wl_display_connect (NULL);
	if (!display) {
		fprintf (stderr, "pointer: no Wayland display\n");
		return 1;
	}

	wl_registry_add_listener (wl_display_get_registry (display), &registry_listener, NULL);
	wl_display_roundtrip (display);
	if (!input) {
		fprintf (stderr, "pointer: the compositor does not offer fake input\n");
		return 1;
	}
	org_kde_kwin_fake_input_authenticate (input, "canvas-repaint", "simulated strokes");

	char line[128];
	while (fgets (line, sizeof line, stdin)) {
		double x, y;
		if (sscanf (line, "m %lf %lf", &x, &y) == 2)
			org_kde_kwin_fake_input_pointer_motion_absolute (input, wl_fixed_from_double (x), wl_fixed_from_double (y));
		else if (line[0] == 'd' || line[0] == 'u')
			org_kde_kwin_fake_input_button (input, BTN_LEFT, line[0] == 'd');
		wl_display_roundtrip (display);
	}
	return 0;
}
