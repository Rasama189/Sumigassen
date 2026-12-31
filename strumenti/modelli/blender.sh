#!/bin/bash
# Esegue uno script dentro Blender senza aprirne la finestra: strumenti/modelli/blender.sh prova.py CARTELLA_FOTO
cd "$(dirname "$0")"
"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P "$1" -- "${@:2}" 2>&1 | grep -v -E "render  +\||^Fra:|^Saved|^$|quit|^Blender 5"
