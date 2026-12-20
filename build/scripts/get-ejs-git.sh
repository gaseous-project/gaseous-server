#!/bin/bash

# This script clones the EmulatorJS repository into the specified directory.
# It is intended to be used in the build process, and run from the project root.
REPO_URL="https://github.com/EmulatorJS/EmulatorJS.git"
SUBREPO_DIR="gaseous-server/wwwroot/emulators/EmulatorJS"
REPO_DIR="./$SUBREPO_DIR"

# Pinned EmulatorJS version: the submodule checkout stays pinned to the commit
# recorded in this repo's git index. Cores are fetched from the matching
# versioned CDN path (https://cdn.emulatorjs.org/<version>/data/cores/).
# To deliberately upgrade both: set FORCE_EJS_REFRESH=1 (bumps the submodule
# to the latest main), update EJS_VERSION below, and commit the new gitlink.
TARGET_BRANCH="main" # branch used only for the deliberate FORCE_EJS_REFRESH bump

EJS_VERSION="${EJS_VERSION:-4.3.0-pre}"

# Recursively mirror all core files from the versioned CDN path into the local cores directory.
# This will overwrite existing files but will not delete extra local files.
# If you want a clean sync, delete the destination directory first.
CORES_URL="${CORES_URL:-https://cdn.emulatorjs.org/$EJS_VERSION/data/cores/}"
DEST_DIR="./gaseous-server/wwwroot/emulators/EmulatorJS/data/cores"

# Set FORCE_EJS_REFRESH=1 to force a full refresh even if cores already exist.
FORCE_EJS_REFRESH="${FORCE_EJS_REFRESH:-0}"

# If cores are already present, skip network work. This keeps Dockerfile steps
# runnable on every build while avoiding duplicate downloads in CI matrix builds.
if [ "$FORCE_EJS_REFRESH" != "1" ] && [ -d "$DEST_DIR" ] && [ "$(find "$DEST_DIR" -type f -print -quit)" ]; then
	echo "EmulatorJS cores already present in $DEST_DIR; skipping download."
	exit 0
fi

if [ "$FORCE_EJS_REFRESH" = "1" ]; then
	echo "FORCE_EJS_REFRESH=1 set; refreshing EmulatorJS cores."
	rm -rf "$DEST_DIR"
fi

# Refresh submodule only when we actually need to download/update assets.
# Default: check out the commit pinned in this repo (no --remote/--force).
# FORCE_EJS_REFRESH=1: deliberate bump to the latest $TARGET_BRANCH.
if [ "$FORCE_EJS_REFRESH" = "1" ]; then
	git submodule update --init --recursive --remote --force "$SUBREPO_DIR"
else
	git submodule update --init --recursive "$SUBREPO_DIR"
fi

mkdir -p "$DEST_DIR"

# Use wget recursive download:
# -r        : recursive
# -np       : no parent (stay within cores/)
# -nH       : don't create host directory
# --cut-dirs=3 : strip '<version>/data/cores' from path so deeper structure starts at cores root
# -R "index.html*" : skip auto-generated index listings
# -P DEST_DIR : set destination prefix
# Existing files are overwritten by default.
wget -r -np -nH --cut-dirs=3 -R "index.html*" -P "$DEST_DIR" "$CORES_URL"

echo "EmulatorJS cores download complete into $DEST_DIR"
