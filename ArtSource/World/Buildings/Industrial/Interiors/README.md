# Shop furnishings

[Room views](Preview.jpg) · [Stock](Closeups.jpg) · [Details](Details.jpg) · [Shading and till orientation](Shading.jpg)

The sheets show Unity prefab previews. From top to bottom the pairs are Books and Cafe, Florist and Hardware, then Pawn and Toys. The pawn shop till in the shading sheet is seen from behind the counter.

## Reusing an item in Unity

Open the building prefab and expand **Shop Furnishings**. Select a single named GameObject inside a display, or select the display group to copy the entire arrangement. Each prop has its own transform, mesh filter and renderer. Furniture carries the original box colliders. Decorative merchandise has no interaction logic. The four interactive pawn upgrades remain under **Interior / Displays**.

For example, copy **Cup** and **Saucer** separately from a Cafe seating group. You can also take a single book from **Shelving / Middle shelf**. Use **Checkout / Till** for a register with the keys facing the shopkeeper. Each [FBX](../../../../../Assets/CatQuarium/Content/Environment/World/Buildings/Interiors) contains separate named models. They use the same Enamel material and [texture atlas](../../../../../Assets/CatQuarium/Content/Environment/World/Buildings/Interiors/Enamel.png).

The LOD Group on Shop Furnishings includes all props at close range. The second level retains the large fixtures. When adding objects to an existing group, assign their renderers to the applicable levels and recalculate bounds. A prop copied outside the hierarchy can be used independently.

## Blender sources

Each .blend contains separate objects in collections organized by display. Repeated items may share mesh data. Object transforms are independent. Make the mesh single-user before editing one copy's geometry in isolation. The texture uses a relative link into the Unity project. Pack resources before transferring a file outside the repository.

Each prop has a bottom pivot. Blender Shade Smooth is applied with sharp edges retained on flat caps, panels and hard corners. Export the separate mesh objects with Apply Transform, -Z forward, Y up, no animation and normals included. Keep object and mesh names, local origins, Unity metadata and the Enamel material remap. Leave the objects separate during export. The Unity prefab stores its own placements and collider data. When editing the layout in Blender also update those placements in Unity.

| Shop | Individual objects | Meshes in FBX | Full-detail triangles |
| --- | ---: | ---: | ---: |
| Books | 404 | 42 | 20,092 |
| Cafe | 112 | 37 | 17,112 |
| Florist | 159 | 98 | 29,796 |
| Hardware | 86 | 31 | 13,300 |
| Pawn | 44 | 20 | 7,172 |
| Toys | 82 | 52 | 13,256 |

Counts cover the decorative assets only. They exclude the shell, original lights, NPCs and interactive pawn displays.
