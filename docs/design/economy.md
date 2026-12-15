# Money and upgrades

[Documentation index](../README.md)

## Fins
The shop's money, shared by everyone and shown at the top right. A new game starts with 500 (`Content/Shop/Economy/Config/Economy`). Sales
to customers earn it and building spends it. The host can change it from the developer console with `Add Fins <amount>`.
Amounts are held as whole cents (`Money`), and config assets are written in Fins.

The balance goes below nothing only when the bills cannot be paid. A shop in debt cannot build, order or buy upgrades
until sales, or selling items for their refund, bring it back.

## Running costs
The shop pays rent, electricity and water. The bill is taken when someone presses **End of Day**.

- **Electricity and water** are metered through the day, which is billed as 12 hours (one a minute at the current day
  length). Removing something stops it adding to the bill, but what it has already used is still owed. Ending the day
  early bills the remaining hours for whatever is still there, so keeping something all day always costs its full
  daily figure.
- **Rent** is a flat daily charge. An empty shop pays only this.

| Source | Rent a day | Electricity an hour | Water an hour |
| --- | --- | --- | --- |
| The shop itself | 20 | | |
| Cash register | | 0.35 | |
| Small tank | | 0.25 | 0.15 |
| Medium tank | | 0.40 | 0.35 |
| Large tank | | 0.65 | 0.60 |
| Store Expansion I, II, III | 30, 50, 80 | 0.80, 1.25, 1.65 | |
| Breeding Room I, II | 40, 60 | 1.25, 2.00 | 1.25, 2.00 |

Shelves cost nothing to run, and nor do personal upgrades. Each tier owned adds its own costs. The rent of the empty
shop and the hours in a day are in `Content/Shop/Economy/Config/Economy`; everything else is **Running Costs** on the item's asset in
`Content/Shop/Building/Config/` (tanks in `Content/Aquatics/Tanks/Config/`) or the tier in `Content/Shop/Upgrades/Config/Upgrades`. The build menu and the upgrade tree show what each will add.

## Upgrades
| Upgrade | For | Effect |
| --- | --- | --- |
| Store Expansion I-III | Business | Opens a wing: first the east one, then two on the west |
| Stock Range I-III | Business | Unlocks more [stock](shop.md#stock) to order: rocks and plants, then water conditioner and driftwood, then filters |
| Breeding Room I-II | Business | Opens a room off the backroom with two [breeding tanks](fishing.md#breeding), then doubles it and adds three |
| Enhanced Fishing Rod I-III | Personal | Quicker bites and reeling; Rare, then Epic, then Legendary fish bite |
| Enhanced Movement Speed | Personal | Faster walking and running |
| Enhanced Bike Speed I-II | Personal | A faster bicycle while you drive |
| Enhanced Bucket I-III | Personal | The bucket holds 8, 10, then 15 fish instead of 5 |

Names, prices and strengths are in `Content/Shop/Upgrades/Config/Upgrades`. Each species' rarity is in `Content/Aquatics/Fishing/Config/Fish/`; every water needs a
common one. The host can set a level for free with the console command `Set Upgrade <kind> <level>`.

The wings and breeding rooms are always there, shut off by walls that `UpgradeGate` removes. The lighting is baked once,
with those walls left out, so growing the shop needs no extra scenarios.
