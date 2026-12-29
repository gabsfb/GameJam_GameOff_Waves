# Aquifer terrain

The source library is Terrain.blend. The three rows share one packed material. Objects are laid out for inspection with pivots centered at the top of the tile, or at the low end elevation for a slope. Local +Y in Blender corresponds to north (+Z) in Unity. Each footprint is 4 by 4 with a 1.5 rise. Keep individual exports at the origin.

The Blender 4.3 script builds the geometry, UVs and four 1024-square atlases procedurally. Occlusion is a multiscale cavity estimate from the material height field. It does not include shadows from other blocks. For a fresh export, from the project root use a scratch folder, for example

    blender -b --factory-startup --python-exit-code 1 -P Tools/Tiles/build.py -- Library/AquiferExport/TerrainKit

This creates Terrain.blend in the parent folder and FBX meshes and PNG maps in TerrainKit. Regeneration rebuilds the original designs and does not preserve manual Blender edits. To regenerate the contact sheet use

    blender -b --factory-startup Library/AquiferExport/Terrain.blend --python-exit-code 1 -P Tools/Tiles/render.py -- //Kit.png

Unity uses the Surface material on combined meshes. Preserve the existing meta files and importer settings when replacing individual FBX or PNG files. Mesh Read/Write is required for combining the tiles in player builds. For brush controls see LEVEL_WORKSHOP.md.
