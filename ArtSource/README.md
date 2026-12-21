# Environment mesh sources

Each file is an editable Blender 5.3 snapshot of the corresponding Unity FBX. The directories mirror Assets/CatQuarium/Content/Environment. Existing procedural source scenes and the aquarium master in the sibling Assets/Cat-Quarium directory remain unchanged. Re-exporting from those masters can overwrite the optimisations here.

## Editing

Open the LOD0 collection to edit the current highest-detail model. LOD1 and LOD2 are hidden Blender previews. Disable LOD0 and enable one preview collection in the Outliner to inspect it. Most previews share the base mesh and apply a Decimate modifier. The small panes, lantern glass and pool surfaces use separate geometry. Unity supplies project materials, lighting and shader behaviour.

Export only the intended base objects with their original names, pivot transforms, axes, scale and material slot order. Preserve the Unity meta file. The building prefabs override material slots by index and WindowImporter uses the finish property to identify windows. Compare the resulting prefab against the original before replacing an FBX.

## Unity verification

129 FBXs request native Mesh LOD generation on import. Unity determines the number of levels and can skip small or constrained meshes. The Blender previews are independent of the Unity levels. The other 19 tree FBXs have existing three-level prefab groups using Reserve/TreeLODs. Scene groups with only a distance cutoff still use their existing cutoff.

MeshAudit.csv records Blender triangle counts for all 214 imported mesh objects. To check actual Unity levels after import, run **Cat-Quarium → Audit Imported Mesh LODs** and inspect Library/ImportedMeshLODs.tsv. Check near and distant silhouettes, wheel rotation, truck door motion, building windows at night, pier colours and foliage coverage. Profile town and reserve views using the same settings as the Performance chapter of docs/Cat-Quarium Technical Document.docx. Recheck baked lighting for changed geometry.

| Optimised FBXs | Original triangles | Current triangles |
| --- | ---: | ---: |
| Seven vehicles | 596,778 | 323,659 |
| BeaconPier | 96,646 | 72,150 |
| Eleven houses | 335,802 | 309,970 |
| Five industrial buildings | 43,044 | 29,874 |

The vehicle pass reduced bevel subdivisions. The pier pass retained the lantern house and tower and preserved palette UVs. Building reductions removed covered faces. Material slots remain a draw-call cost, especially on repeated houses and vehicles. These counts represent one copy of each FBX. They exclude native Unity mesh assets, procedural geometry and repeated instances.
