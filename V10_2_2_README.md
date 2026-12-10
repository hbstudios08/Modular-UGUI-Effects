# V10.2.2 — Shape catalog and neutral effects
Install over V10.2.1. Refresh presets in the generator and runtime Inspector after Unity imports files.
Circle and Pill are built-in basic shape entries; their packaged JSON aliases are hidden from the shape list. White Border Mask and White Spark Mask are excluded from that list but retained for legacy use. Existing recipe files are unchanged. Nine neutral effect presets are placed in the shared runtime Resources/ModularUI/Presets folder.
For tintable baked assets export a neutral PNG and use default UI material and Image.color. Tint multiplies every RGB channel, including highlights and borders. Runtime gradient replacement may override the tint; disable baked effect modules on the exported Image.
Unity compilation and rendering require in-editor testing. Run Tools > Modular UI > Validate Shared Generator Presets.
