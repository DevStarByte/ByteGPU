# dmgbuild settings for the ByteGPU .dmg: the window looks like the game's board (dmg-background.svg).
# package.sh runs: dmgbuild -s dmg-settings.py -D app=<ByteGPU.app> -D background=<bg.tiff> -D icon=<icns> ByteGPU <out.dmg>
import os.path

app = defines["app"]  # noqa: F821 (provided by dmgbuild)
app_name = os.path.basename(app)

format = "UDZO"
filesystem = "HFS+"
files = [app]
symlinks = {"Applications": "/Applications"}
icon = defines["icon"]  # noqa: F821  volume icon

background = defines["background"]  # noqa: F821  640x400, with a 1280x800 Retina image in the same TIFF
window_rect = ((200, 160), (640, 400))
default_view = "icon-view"
show_status_bar = False
show_tab_view = False
show_toolbar = False
show_pathbar = False
show_sidebar = False

# Icon centers; they sit in the background's two chip sockets, the labels inside them.
icon_size = 96
text_size = 13
icon_locations = {app_name: (170, 196), "Applications": (470, 196)}
arrange_by = None
