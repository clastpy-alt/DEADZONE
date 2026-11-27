#!/bin/sh
# PHASE 09.5 quality sample: regenerates the three showcase assets straight into the Unity project (idempotent, overwrites only these files).
# Usage: sh Tools/Blender/build_showcase.sh [--preview]
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"
cd "$(dirname "$0")/../.."
A=Assets/_Game/Art
mkdir -p $A/Showcase/HQ $A/Showcase/Tile $A/Characters/Marcus_Q
"$B" --background --python Tools/Blender/build_hq.py -- $A/Showcase/HQ "$@"
"$B" --background --python Tools/Blender/build_tile.py -- $A/Showcase/Tile "$@"
"$B" --background --python Tools/Blender/build_marcus.py -- $A/Characters/Marcus/Marcus_Proto.fbx $A/Characters/Marcus_Q "$@"
