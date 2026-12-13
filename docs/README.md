# Cat-Quarium documentation

Paths in these pages that start with `Content/`, `Scripts/` or `Editor/` are under `Assets/CatQuarium/`.

## Game design
- [Overview](design/overview.md): the vision, and what is built so far
- [Fishing and fish](design/fishing.md)
- [The shop](design/shop.md)
- [Money and upgrades](design/economy.md)
- [The world](design/world.md)
- [Controls, co-op and saving](design/controls-and-coop.md)

## Code
- [Development](development.md): code layout, tuning, editor tools, tests
- [API reference](api/README.md): every public type and member, and the network calls

The API reference is generated from the `///` comments. After changing the code's public surface, run this from the
repository root and commit the result:

```sh
dotnet run --project Tools/ApiDocs
```
