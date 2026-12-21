# API reference

Generated from `Assets/CatQuarium/Scripts` by `dotnet run --project Tools/ApiDocs`. Do not edit by hand.

## [CatQuarium.Aquatics.Breeding](CatQuarium.Aquatics.Breeding.md)

- [`BreedingRefusal`](CatQuarium.Aquatics.Breeding.md#breedingrefusal): Why a tank's fish will not breed.
- [`BreedingRoom`](CatQuarium.Aquatics.Breeding.md#breedingroom): The breeding room's tanks.
- [`BreedingRoom.Spot`](CatQuarium.Aquatics.Breeding.md#breedingroomspot)
- [`BreedingRules`](CatQuarium.Aquatics.Breeding.md#breedingrules): Which fish breed, and what their young are like.
- [`BreedingSO`](CatQuarium.Aquatics.Breeding.md#breedingso): Tuning for breeding: how many young a pair has and what they take after.
- [`BreedingTank`](CatQuarium.Aquatics.Breeding.md#breedingtank): Lets the pair in a tank have young overnight.

## [CatQuarium.Aquatics.Fishing](CatQuarium.Aquatics.Fishing.md)

- [`CatchBanner`](CatQuarium.Aquatics.Fishing.md#catchbanner): A banner in the middle of the screen announcing a catch, with the fish turning slowly beside the text.
- [`FishBucketStore`](CatQuarium.Aquatics.Fishing.md#fishbucketstore): The host's copy of every player's fish, Fishdex and personal upgrade levels.
- [`FishCatch`](CatQuarium.Aquatics.Fishing.md#fishcatch): One caught fish.
- [`FishLook`](CatQuarium.Aquatics.Fishing.md#fishlook): Makes a stand-in fish look like a species.
- [`FishPreview`](CatQuarium.Aquatics.Fishing.md#fishpreview): A fish turning slowly in front of its own small camera, far from the world, drawn to a texture for the screen.
- [`FishRarity`](CatQuarium.Aquatics.Fishing.md#fishrarity): Which fishing rod a species needs: each step up takes one more rod upgrade.
- [`FishRecord`](CatQuarium.Aquatics.Fishing.md#fishrecord): A caught fish as sent over the network: assets are referred to by their position in the fish list.
- [`FishSO`](CatQuarium.Aquatics.Fishing.md#fishso): A catchable fish species.
- [`FishSwimming`](CatQuarium.Aquatics.Fishing.md#fishswimming): How fish swim in a tank: slowly, with a short sprint now and then.
- [`Fishdex`](CatQuarium.Aquatics.Fishing.md#fishdex): Every species one player has caught on the line.
- [`FishdexEntry`](CatQuarium.Aquatics.Fishing.md#fishdexentry): What one player knows of a species they have caught.
- [`FishdexRecord`](CatQuarium.Aquatics.Fishing.md#fishdexrecord): A Fishdex entry as sent over the network, with the species by its position in the fish list.
- [`FishingController`](CatQuarium.Aquatics.Fishing.md#fishingcontroller): One player's fishing.
- [`FishingHotspot`](CatQuarium.Aquatics.Fishing.md#fishinghotspot): A shared patch on one water surface.
- [`FishingHud`](CatQuarium.Aquatics.Fishing.md#fishinghud): Shows prompts, cast power, line tension and catch results.
- [`FishingSO`](CatQuarium.Aquatics.Fishing.md#fishingso): Tuning for casting, biting and reeling.
- [`FishingSession`](CatQuarium.Aquatics.Fishing.md#fishingsession): Rules of one angler's fishing, independent of input and scene objects.
- [`FishingState`](CatQuarium.Aquatics.Fishing.md#fishingstate): Stage of a fishing attempt.
- [`HotspotHit`](CatQuarium.Aquatics.Fishing.md#hotspothit): Rewards locked in at splashdown.
- [`LossReason`](CatQuarium.Aquatics.Fishing.md#lossreason): Why a fishing attempt ended without a catch.
- [`PlayerFishBucket`](CatQuarium.Aquatics.Fishing.md#playerfishbucket): One player's fish and Fishdex.
- [`RodBender`](CatQuarium.Aquatics.Fishing.md#rodbender): Moves a rod's base as if held in paws, and bends its bone chain so its tip points at a target.
- [`RodMeshBuilder`](CatQuarium.Aquatics.Fishing.md#rodmeshbuilder): Builds a tapered rod mesh skinned to a chain of bones stacked along +Y from the origin.

## [CatQuarium.Aquatics.Tanks](CatQuarium.Aquatics.Tanks.md)

- [`AlgaeSheet`](CatQuarium.Aquatics.Tanks.md#algaesheet): The algae left on a pane of glass being scraped, as a grid of cells.
- [`AquaLightChoice`](CatQuarium.Aquatics.Tanks.md#aqualightchoice): A colour for the tank's lamp.
- [`AquaPiece`](CatQuarium.Aquatics.Tanks.md#aquapiece): A rock or plant standing in a display tank.
- [`AquaPieceChoice`](CatQuarium.Aquatics.Tanks.md#aquapiecechoice): A rock, piece of wood or plant.
- [`AquaPieceKind`](CatQuarium.Aquatics.Tanks.md#aquapiecekind): Which tab of the decorating screen a piece is listed under.
- [`Aquascape`](CatQuarium.Aquatics.Tanks.md#aquascape): What players have built in a display tank.
- [`AquascapeCatalogSO`](CatQuarium.Aquatics.Tanks.md#aquascapecatalogso): Everything a display tank can be decorated with, and the limits on doing so.
- [`AquascapePanel`](CatQuarium.Aquatics.Tanks.md#aquascapepanel): The local player decorating a display tank: the camera moves up to the glass, a panel at the side offers things to put in, and the cursor sculpts and paints the ground, places pieces, drags them about and turns hardscape by its gimbal.
- [`AquascapeView`](CatQuarium.Aquatics.Tanks.md#aquascapeview): Shows what is in a display tank: its ground and the paint on it, its pieces and the colour of its lamp.
- [`BreedingTankSO`](CatQuarium.Aquatics.Tanks.md#breedingtankso): A tank fixed in the breeding room.
- [`CoverKind`](CatQuarium.Aquatics.Tanks.md#coverkind): Something that can be painted onto the substrate.
- [`CoverSurface`](CatQuarium.Aquatics.Tanks.md#coversurface): Shows the moss and grass painted on a substrate: a skin just above the ground, with a texture that is clear wherever nothing is painted.
- [`DisplayTankSO`](CatQuarium.Aquatics.Tanks.md#displaytankso): A tank on its own stand that players aquascape.
- [`FeedingPanel`](CatQuarium.Aquatics.Tanks.md#feedingpanel): The local player feeding a tank: the camera moves to the glass and a bottle of flakes above the water follows their hand, on the mouse or the left stick.
- [`FeedingRules`](CatQuarium.Aquatics.Tanks.md#feedingrules): When tanks are fed.
- [`FishTank`](CatQuarium.Aquatics.Tanks.md#fishtank): A placed tank.
- [`FlakeFloat`](CatQuarium.Aquatics.Tanks.md#flakefloat): Makes falling flakes float: below the water's surface each one brakes, then drifts and barely sinks.
- [`Gimbal`](CatQuarium.Aquatics.Tanks.md#gimbal): Rings around a thing in the world, one for each axis it can be turned on.
- [`GlassCleaningPanel`](CatQuarium.Aquatics.Tanks.md#glasscleaningpanel): The local player cleaning a tank: the camera moves up to the glass on their side and they drag a scraper across it, taking off the film of algae.
- [`ITankNote`](CatQuarium.Aquatics.Tanks.md#itanknote): Something on a tank that has a line to add to the tank's screen.
- [`JerkMeter`](CatQuarium.Aquatics.Tanks.md#jerkmeter): Counts jerks of a shaker: downward strokes that go far enough, fast enough.
- [`MeshPick`](CatQuarium.Aquatics.Tanks.md#meshpick): Where a ray meets the actual surface of a mesh, for pointing at things that have no collider.
- [`SelectionOutline`](CatQuarium.Aquatics.Tanks.md#selectionoutline): A thin line around something, seen by one camera for one frame.
- [`SubstrateChoice`](CatQuarium.Aquatics.Tanks.md#substratechoice): A kind of ground.
- [`SubstrateCover`](CatQuarium.Aquatics.Tanks.md#substratecover): What is painted on a display tank's substrate, on the same grid as its heights.
- [`SubstrateField`](CatQuarium.Aquatics.Tanks.md#substratefield): The ground of a display tank: a grid of heights that brushes reshape.
- [`SubstrateMesh`](CatQuarium.Aquatics.Tanks.md#substratemesh): Turns a substrate's heights into a mesh: its surface, and the four sides seen through the glass.
- [`SubstrateTool`](CatQuarium.Aquatics.Tanks.md#substratetool): What the brush does to a display tank's substrate: shape it, or paint on it.
- [`TankAlgaeView`](CatQuarium.Aquatics.Tanks.md#tankalgaeview): The green film that grows over a tank's glass: even all over, and stronger the dirtier the tank.
- [`TankAlgaeView.Pane`](CatQuarium.Aquatics.Tanks.md#tankalgaeviewpane): One side of the glass, in the world, as seen by someone facing it.
- [`TankCareSO`](CatQuarium.Aquatics.Tanks.md#tankcareso): How fast tanks get dirty and what that does to the fish.
- [`TankFishView`](CatQuarium.Aquatics.Tanks.md#tankfishview): Shows a tank's fish swimming: as their species' model, or as simple shapes if it has none.
- [`TankInventory`](CatQuarium.Aquatics.Tanks.md#tankinventory): A tank's fish, limited by the tank rules rather than by a count.
- [`TankPanel`](CatQuarium.Aquatics.Tanks.md#tankpanel): Screen for the tank you are looking at: moving fish, cleaning it, and pricing what is in it or, for a display tank, going on to decorate it.
- [`TankPriceTags`](CatQuarium.Aquatics.Tanks.md#tankpricetags): Price tags on a tank's glass, one for each species in it.
- [`TankRefusal`](CatQuarium.Aquatics.Tanks.md#tankrefusal): Why a fish cannot go into a tank.
- [`TankRules`](CatQuarium.Aquatics.Tanks.md#tankrules): What may live in a tank.
- [`TankSO`](CatQuarium.Aquatics.Tanks.md#tankso): A tank size.
- [`TankWheel`](CatQuarium.Aquatics.Tanks.md#tankwheel): The circle on the crosshair for the tank you are looking at.

## [CatQuarium.Core.Controls](CatQuarium.Core.Controls.md)

- [`ActiveDevice`](CatQuarium.Core.Controls.md#activedevice): Whether the player last used a gamepad or the keyboard and mouse.
- [`ControlNames`](CatQuarium.Core.Controls.md#controlnames): Names the keys and buttons in prompts.

## [CatQuarium.Core.DevConsole](CatQuarium.Core.DevConsole.md)

- [`CommandException`](CatQuarium.Core.DevConsole.md#commandexception): Thrown by a console command that can't do what was asked; the message is shown to the user.
- [`CommandRegistry`](CatQuarium.Core.DevConsole.md#commandregistry): Holds the console commands and runs typed lines against them.
- [`CommandResult`](CatQuarium.Core.DevConsole.md#commandresult): Outcome of running a console line.
- [`Completion`](CatQuarium.Core.DevConsole.md#completion): Result of completing a partly typed command name.
- [`ConsoleCommand`](CatQuarium.Core.DevConsole.md#consolecommand): A registered console command.
- [`ConsoleCommandAttribute`](CatQuarium.Core.DevConsole.md#consolecommandattribute): Makes a static method a developer console command; it is found automatically.
- [`DevConsole`](CatQuarium.Core.DevConsole.md#devconsole): The developer console: runs commands and tracks whether its window is open.
- [`DevConsoleSettingsSO`](CatQuarium.Core.DevConsole.md#devconsolesettingsso): Setup of the developer console window.
- [`FrameStats`](CatQuarium.Core.DevConsole.md#framestats): Rolling record of the most recent frame times, for the average and the 1% low frame rate.

## [CatQuarium.Core.Dialogue](CatQuarium.Core.Dialogue.md)

- [`DialogueCharacterSO`](CatQuarium.Core.Dialogue.md#dialoguecharacterso): Someone who speaks in dialogues: their name, role and artwork.
- [`DialogueChoice`](CatQuarium.Core.Dialogue.md#dialoguechoice): One thing the player can answer, and where that leads.
- [`DialogueSO`](CatQuarium.Core.Dialogue.md#dialogueso): A conversation, built from a dialogue graph file when Unity imports it.
- [`DialogueSession`](CatQuarium.Core.Dialogue.md#dialoguesession): One run through a dialogue: which line is being said, and the events passed on the way to it.
- [`DialogueStep`](CatQuarium.Core.Dialogue.md#dialoguestep): One step of a dialogue: a line someone says, or an event sent to the game.

## [CatQuarium.Core.Events](CatQuarium.Core.Events.md)

- [`EventBus`](CatQuarium.Core.Events.md#eventbus): Every event bus, so they can be emptied together.
- [`EventBus<T>`](CatQuarium.Core.Events.md#eventbust): A global channel for one kind of event, identified by its payload type.

## [CatQuarium.Core.Items](CatQuarium.Core.Items.md)

- [`Inventory<T>`](CatQuarium.Core.Items.md#inventoryt): An ordered, size-limited collection that announces its changes.

## [CatQuarium.Core.Net](CatQuarium.Core.Net.md)

- [`ConnectionMenu`](CatQuarium.Core.Net.md#connectionmenu): Title screen and session selection, shown while this machine is out of game.
- [`CoopSO`](CatQuarium.Core.Net.md#coopso): Connection settings for co-op play.
- [`PlayerIdentity`](CatQuarium.Core.Net.md#playeridentity): A random id kept on this machine, so a host's save can recognise the player again.

## [CatQuarium.Core.Save](CatQuarium.Core.Save.md)

- [`GameSave`](CatQuarium.Core.Save.md#gamesave): The host's saving and loading.
- [`SaveData`](CatQuarium.Core.Save.md#savedata): Everything one save holds.
- [`SaveSlotRows`](CatQuarium.Core.Save.md#saveslotrows): The save slots on the host screen.
- [`SaveStore`](CatQuarium.Core.Save.md#savestore): The save files, one per slot, in a folder.
- [`SavedAquascape`](CatQuarium.Core.Save.md#savedaquascape): A display tank's contents.
- [`SavedBreedingTank`](CatQuarium.Core.Save.md#savedbreedingtank): A tank in one spot of the breeding room.
- [`SavedBucket`](CatQuarium.Core.Save.md#savedbucket): One player's caught fish, personal upgrades and Fishdex.
- [`SavedCrate`](CatQuarium.Core.Save.md#savedcrate)
- [`SavedDelivery`](CatQuarium.Core.Save.md#saveddelivery): Stock ordered and not yet unloaded.
- [`SavedDexEntry`](CatQuarium.Core.Save.md#saveddexentry): A species a player has caught, for their Fishdex.
- [`SavedDirt`](CatQuarium.Core.Save.md#saveddirt): Something standing on the shop floor, with what it holds.
- [`SavedFeeding`](CatQuarium.Core.Save.md#savedfeeding): When a tank was last fed.
- [`SavedFish`](CatQuarium.Core.Save.md#savedfish)
- [`SavedFishRequest`](CatQuarium.Core.Save.md#savedfishrequest): The fish a collector in town is waiting for.
- [`SavedHiring`](CatQuarium.Core.Save.md#savedhiring): The job listing, applicant or hired worker.
- [`SavedPiece`](CatQuarium.Core.Save.md#savedpiece): A rock or plant in a display tank.
- [`SavedPlaceable`](CatQuarium.Core.Save.md#savedplaceable)
- [`SavedPrice`](CatQuarium.Core.Save.md#savedprice): A price the players set for a product or species.
- [`SavedSpot`](CatQuarium.Core.Save.md#savedspot): Products in one spot of a product shelf.
- [`SavedTank`](CatQuarium.Core.Save.md#savedtank): A tank in one slot of a tank shelf.
- [`SlotState`](CatQuarium.Core.Save.md#slotstate): What a save slot holds.

## [CatQuarium.Core.UI](CatQuarium.Core.UI.md)

- [`DocumentLabel`](CatQuarium.Core.UI.md#documentlabel): The text of one label in a document.
- [`ListRow`](CatQuarium.Core.UI.md#listrow): One line in a list, usually with a button that acts on it.
- [`PieSlice`](CatQuarium.Core.UI.md#pieslice): A slice of a ring, filling its element and drawn in its text colour.
- [`PriceRow`](CatQuarium.Core.UI.md#pricerow): A name, an amount and buttons that step it up and down.
- [`PriceTag`](CatQuarium.Core.UI.md#pricetag): A small board in the world with one line of text.
- [`RowList`](CatQuarium.Core.UI.md#rowlist): A scrolling list of rows.

## [CatQuarium.Editor](CatQuarium.Editor.md)

- [`ContentAssets`](CatQuarium.Editor.md#contentassets): Finds assets of the game by name, so that tools and tests need not know which folder each is kept in.
- [`MeshLodAudit`](CatQuarium.Editor.md#meshlodaudit)
- [`RoadLine`](CatQuarium.Editor.md#roadline): The middle of a road as a run of points, measured along from its start.
- [`RoadMesh`](CatQuarium.Editor.md#roadmesh): The shapes making up one road: flat strips along its line, cut away where other roads cross it.
- [`RoadMesh.Strips`](CatQuarium.Editor.md#roadmeshstrips)
- [`TownBuilder`](CatQuarium.Editor.md#townbuilder): Rebuilds the town's buildings and street furniture as ProBuilder meshes, keeping footprints, names and colliders.
- [`TownPrefabs`](CatQuarium.Editor.md#townprefabs): Turns the town's shops and houses into prefabs, so a building is edited in one place.

## [CatQuarium.Editor.Dialogue](CatQuarium.Editor.Dialogue.md)

- [`DialogueCompiler`](CatQuarium.Editor.Dialogue.md#dialoguecompiler): Checks a dialogue graph and turns it into the steps the game runs.
- [`DialogueGraph`](CatQuarium.Editor.Dialogue.md#dialoguegraph): The graph a dialogue is written in.
- [`DialogueImporter`](CatQuarium.Editor.Dialogue.md#dialogueimporter): Builds a dialogue graph file into the `DialogueSO` the game reads, as the file's main asset.
- [`DialogueNode`](CatQuarium.Editor.Dialogue.md#dialoguenode): A node that can be reached from another one.
- [`DialogueProblem`](CatQuarium.Editor.Dialogue.md#dialogueproblem): Something wrong with a dialogue graph, and the node it is about, if any.
- [`EventNode`](CatQuarium.Editor.Dialogue.md#eventnode): Tells the character's script that the conversation got here, by name.
- [`LineNode`](CatQuarium.Editor.Dialogue.md#linenode): Something a character says, with up to three answers for the player.
- [`StartNode`](CatQuarium.Editor.Dialogue.md#startnode): Where the conversation begins.

## [CatQuarium.Editor.Items](CatQuarium.Editor.Items.md)

- [`FishMeshBuilder`](CatQuarium.Editor.Items.md#fishmeshbuilder): Makes a fish model from a picture of one seen from the side.
- [`FishModelSection`](CatQuarium.Editor.Items.md#fishmodelsection): The part of the item editor that makes a fish's model from a picture and shows the result.
- [`ItemCategory`](CatQuarium.Editor.Items.md#itemcategory): A tab of the item editor: which catalog its items come from, and which of their fields are prices and models.
- [`ItemDuplicator`](CatQuarium.Editor.Items.md#itemduplicator): Makes a new item out of an existing one.
- [`ItemEditorWindow`](CatQuarium.Editor.Items.md#itemeditorwindow): Every item in the game in one window: prices to compare and change down the list, and the selected item's settings and model beside it.
- [`ItemEntry`](CatQuarium.Editor.Items.md#itementry): One thing the item editor lists: a whole asset, such as a product, or one element of a list inside an asset, such as an upgrade tier.
- [`PrefabParts`](CatQuarium.Editor.Items.md#prefabparts): The meshes and materials inside a prefab, read and changed without opening it.

## [CatQuarium.Editor.Water](CatQuarium.Editor.Water.md)

- [`FlowMapAsset`](CatQuarium.Editor.Water.md#flowmapasset): Reads and writes the reserve flow map PNG with the import settings the water shader needs.
- [`FlowMapBaker`](CatQuarium.Editor.Water.md#flowmapbaker): Bakes the reserve flow map from the `WaterFlowSpline` objects in the open scene: flow runs along each spline, its speed follows the slope of the water surface underneath, steep drops leave foam that trails off downstream, and a spline's last stretch can spread out and fade for an estuary.
- [`FlowMapCodec`](CatQuarium.Editor.Water.md#flowmapcodec): The flow map's pixel format, shared by the baker, the painter and the shader.
- [`FlowMapPainter`](CatQuarium.Editor.Water.md#flowmappainter): Scene-view brush for the reserve flow map.
- [`ReserveWalkability`](CatQuarium.Editor.Water.md#reservewalkability): A coarse grid model of where a player on foot can go in the nature reserve, built from the saved terrain and water meshes: the walking rules (slope, wading depth, tree and rock colliders) are the character's, so a search over it says whether a place can be reached without relying on any painted trail.
- [`ReserveWalkability.Body`](CatQuarium.Editor.Water.md#reservewalkabilitybody): The water bodies of the reserve.

## [CatQuarium.Environment](CatQuarium.Environment.md)

- [`PipelineCapabilities`](CatQuarium.Environment.md#pipelinecapabilities): What the active render pipeline asset provides, for shaders that have a cheaper fallback.

## [CatQuarium.Environment.Audio](CatQuarium.Environment.Audio.md)

- [`Music`](CatQuarium.Environment.Audio.md#music): Plays the game's music from anywhere.
- [`MusicSO`](CatQuarium.Environment.Audio.md#musicso): A piece of music and how to play it, passed to `Music.Play`.

## [CatQuarium.Environment.Day](CatQuarium.Environment.Day.md)

- [`DayCycle`](CatQuarium.Environment.Day.md#daycycle): The shared clock.
- [`DayEventReached`](CatQuarium.Environment.Day.md#dayeventreached): A time listed in the day config was reached.
- [`DayLighting`](CatQuarium.Environment.Day.md#daylighting): Moves the sun and the moon, and sets the sky and ambient light to match the time of day.
- [`DayPhase`](CatQuarium.Environment.Day.md#dayphase): The parts of a day, in order.
- [`DayPhaseChanged`](CatQuarium.Environment.Day.md#dayphasechanged): A part of the day began, or was already under way when this machine joined.
- [`DaySO`](CatQuarium.Environment.Day.md#dayso): How long a day lasts, what happens during it and how it is lit.
- [`DayTimedEvent`](CatQuarium.Environment.Day.md#daytimedevent): A named moment in the day.
- [`DayTimeline`](CatQuarium.Environment.Day.md#daytimeline): Turns the time since morning into parts of the day, and announces on the event bus what has been reached.
- [`DayTimelineHud`](CatQuarium.Environment.Day.md#daytimelinehud): The bar showing the whole day: its parts, the icons of events that have one, and a marker for the time now.
- [`EndDayButton`](CatQuarium.Environment.Day.md#enddaybutton): The button that ends the day, usable only at night.
- [`LightingScenarios`](CatQuarium.Environment.Day.md#lightingscenarios): The times of day the bounce light is baked for, and how the game blends between them.

## [CatQuarium.Environment.Npc](CatQuarium.Environment.Npc.md)

- [`CollectorSpawner`](CatQuarium.Environment.Npc.md#collectorspawner): Now and then sends the fish collector to the shop, the way customers come, and sends them back on the day an accepted request is due, whether or not the shop is open.
- [`CollectorVisitor`](CatQuarium.Environment.Npc.md#collectorvisitor): The fish collector, arriving like a customer: they walk into the shop, wait for someone to talk to them, then go.
- [`FishRequestLedger`](CatQuarium.Environment.Npc.md#fishrequestledger): The fish the collector is asking for and by when.
- [`FishRequestRules`](CatQuarium.Environment.Npc.md#fishrequestrules): The rules for a fish request: which fish may be asked for, how long a request lasts and what it pays.
- [`FishRequestSO`](CatQuarium.Environment.Npc.md#fishrequestso): What a fish-collecting townsperson asks for, how long they give you and what they pay.
- [`RequestPanel`](CatQuarium.Environment.Npc.md#requestpanel): The screen for choosing which fish to hand to a fish-collecting townsperson.
- [`ShopNpc`](CatQuarium.Environment.Npc.md#shopnpc): A shopkeeper who stands in a town shop and talks.
- [`ShopNpcSO`](CatQuarium.Environment.Npc.md#shopnpcso): Who stands in a town shop and what they say.
- [`TownNpc`](CatQuarium.Environment.Npc.md#townnpc): A cat that walks to a spot in the town, pauses, and picks another.
- [`TownNpcSO`](CatQuarium.Environment.Npc.md#townnpcso): The townsfolk and how they wander.

## [CatQuarium.Environment.Sky](CatQuarium.Environment.Sky.md)

- [`CloudStyle`](CatQuarium.Environment.Sky.md#cloudstyle): How the clouds are drawn.
- [`SkyDetail`](CatQuarium.Environment.Sky.md#skydetail): How many samples the sky takes.
- [`SkyRenderer`](CatQuarium.Environment.Sky.md#skyrenderer): Drives the scene's sky material: where the sun and moon are, the clouds' drift and style, and the haze, which is also set as the scene's fog.
- [`SkySO`](CatQuarium.Environment.Sky.md#skyso): How the sky looks: its air, the haze on the horizon and its clouds.

## [CatQuarium.Environment.Vehicles](CatQuarium.Environment.Vehicles.md)

- [`ArcadeWheel`](CatQuarium.Environment.Vehicles.md#arcadewheel): A raycast wheel, ported from Delivery Mayhem.
- [`Bicycle`](CatQuarium.Environment.Vehicles.md#bicycle): A networked bicycle with two seats, after Delivery Mayhem's NetworkMotorbike.
- [`BicycleMotor`](CatQuarium.Environment.Vehicles.md#bicyclemotor): Semi-arcade raycast vehicle simulation, ported from Delivery Mayhem's motorbike.
- [`BicycleSO`](CatQuarium.Environment.Vehicles.md#bicycleso): Tuning for bicycles: how they drive, stay upright, lean and are filmed.
- [`BicycleStand`](CatQuarium.Environment.Vehicles.md#bicyclestand): Where bicycles come from.
- [`BikeLean`](CatQuarium.Environment.Vehicles.md#bikelean): Visual-only lean into corners, ported from Delivery Mayhem.
- [`BikeSeat`](CatQuarium.Environment.Vehicles.md#bikeseat): A place on a bicycle.
- [`NoRidingZone`](CatQuarium.Environment.Vehicles.md#noridingzone): A rectangle of ground that bicycles cannot be ridden into.
- [`ObservedVelocity`](CatQuarium.Environment.Vehicles.md#observedvelocity): Velocity measured from recent positions, ported from Delivery Mayhem.
- [`PlayerRider`](CatQuarium.Environment.Vehicles.md#playerrider): A player on a bicycle: getting on and off, the controls, and the camera.
- [`VehicleFollowCamera`](CatQuarium.Environment.Vehicles.md#vehiclefollowcamera): A chase camera, ported from Delivery Mayhem: trails a vehicle, or orbits it for a passenger looking around.

## [CatQuarium.Environment.World](CatQuarium.Environment.World.md)

- [`Road`](CatQuarium.Environment.World.md#road): A road or path drawn along the splines beside it.
- [`RoadKind`](CatQuarium.Environment.World.md#roadkind)
- [`StreetLamps`](CatQuarium.Environment.World.md#streetlamps): Switches outdoor lighting at night.
- [`WaterBody`](CatQuarium.Environment.World.md#waterbody): Marks a water surface collider on the Water layer with the kind of water it is.
- [`WaterFlowSpline`](CatQuarium.Environment.World.md#waterflowspline): Authoring data for the flow-map baker: a spline that follows a stretch of moving water, downstream first.
- [`WaterProbe`](CatQuarium.Environment.World.md#waterprobe): Measures how deep the water is at a point.
- [`WaterQuality`](CatQuarium.Environment.World.md#waterquality): Switches the water shader to its flat fallback when the active pipeline asset has no camera depth or opaque texture (the Mobile quality level), so the depth fade and refraction never read an unbound texture.
- [`WaterType`](CatQuarium.Environment.World.md#watertype): Kinds of water.

## [CatQuarium.Player](CatQuarium.Player.md)

- [`FirstPersonController`](CatQuarium.Player.md#firstpersoncontroller): First-person movement and look.
- [`HandUse`](CatQuarium.Player.md#handuse): What a cat's paws are busy with.
- [`LocalPlayerSetup`](CatQuarium.Player.md#localplayersetup): Turns on input, camera, audio and HUD for this machine's own cat, and the visible body for everyone else's.
- [`PlayerHands`](CatQuarium.Player.md#playerhands): Lets one activity at a time use a player's paws.
- [`PlayerMenu`](CatQuarium.Player.md#playermenu): Base for screens that take over the cursor.
- [`PlayerMovementSO`](CatQuarium.Player.md#playermovementso): Tuning for the first-person controller.
- [`SelectionInput`](CatQuarium.Player.md#selectioninput): Choosing one of a row of things with number keys, the mouse wheel or previous and next buttons.
- [`SprintInput`](CatQuarium.Player.md#sprintinput): Whether to sprint: a key is held for it, but a gamepad button turns it on and off, as holding down a stick that is also steering is awkward.
- [`StickPointer`](CatQuarium.Player.md#stickpointer): A pointer for the screens worked by pointing at things: the mouse, or the left stick with the south button.
- [`TabbedMenu`](CatQuarium.Player.md#tabbedmenu): A screen split into tabs, opened and closed by one action, with two more to step between the tabs.
- [`ViewGlide`](CatQuarium.Player.md#viewglide): Moves the player's camera smoothly to something being used, and back to the cat's eyes afterwards.

## [CatQuarium.Player.Equipment](CatQuarium.Player.Equipment.md)

- [`EquipmentCatalogSO`](CatQuarium.Player.Equipment.md#equipmentcatalogso): All equipment, referred to over the network by position, and the size of the hotbar.
- [`EquipmentPickup`](CatQuarium.Player.Equipment.md#equipmentpickup): A piece of equipment lying in the world, on a rack or off it.
- [`EquipmentRack`](CatQuarium.Player.Equipment.md#equipmentrack): Puts equipment out on its spots when the host starts, and brings strays back.
- [`EquipmentSO`](CatQuarium.Player.Equipment.md#equipmentso): A tool a player can keep in their hotbar.
- [`HotbarHud`](CatQuarium.Player.Equipment.md#hotbarhud): The row of hotbar slots on screen.
- [`HotbarSlots`](CatQuarium.Player.Equipment.md#hotbarslots): Fixed numbered slots.
- [`PlayerHotbar`](CatQuarium.Player.Equipment.md#playerhotbar): A player's equipment slots.
- [`RackItemState`](CatQuarium.Player.Equipment.md#rackitemstate): Where a rack position's item is.
- [`RackSlot`](CatQuarium.Player.Equipment.md#rackslot): One position on a rack, aimed at to put an item back on it or to call its item back.

## [CatQuarium.Player.Interaction](CatQuarium.Player.Interaction.md)

- [`DialoguePanel`](CatQuarium.Player.Interaction.md#dialoguepanel): The dialogue box: who is speaking, what they say, and up to three answers lettered A, B and C.
- [`IDialogueHost`](CatQuarium.Player.Interaction.md#idialoguehost): Whoever a dialogue is held with.
- [`IInteractable`](CatQuarium.Player.Interaction.md#iinteractable): Something the interact button acts on.
- [`InteractionPanel`](CatQuarium.Player.Interaction.md#interactionpanel): A screen opened by interacting with something, and closed by pressing the button again unless overridden.
- [`PlayerInteractor`](CatQuarium.Player.Interaction.md#playerinteractor): The local player's interact button: acts on what they look at, and says what it will do.
- [`RadialChoice`](CatQuarium.Player.Interaction.md#radialchoice): Which of the equal slices of a wheel a direction points at.

## [CatQuarium.Player.Menu](CatQuarium.Player.Menu.md)

- [`PlayerMenuPanel`](CatQuarium.Player.Menu.md#playermenupanel): The player's own screen: what they are carrying, how the shop is doing, and their Fishdex.

## [CatQuarium.Shop](CatQuarium.Shop.md)

- [`ShopSign`](CatQuarium.Shop.md#shopsign): The sign by the door that says whether the shop is open.

## [CatQuarium.Shop.Building](CatQuarium.Shop.Building.md)

- [`BuildArea`](CatQuarium.Shop.Building.md#buildarea): An indoor floor where players can place things.
- [`BuildArea.Section`](CatQuarium.Shop.Building.md#buildareasection): More floor, in the same coordinates as the main floor, usable from a level up.
- [`BuildCatalogSO`](CatQuarium.Shop.Building.md#buildcatalogso): Everything in the build menu, in menu order.
- [`BuildMenuPanel`](CatQuarium.Shop.Building.md#buildmenupanel): Screen showing everything that can be built, a tab for each category, and a tab to start selling.
- [`ClearSpace`](CatQuarium.Shop.Building.md#clearspace): Where things may be set down.
- [`FreePickUp`](CatQuarium.Shop.Building.md#freepickup): For placed objects that hold nothing, so can always be picked up.
- [`FreePlace`](CatQuarium.Shop.Building.md#freeplace): Footprint maths for placing things anywhere on a floor, at any angle.
- [`IPickUpRule`](CatQuarium.Shop.Building.md#ipickuprule): Lets a placed object say whether it can be sold or moved at the moment.
- [`PlaceableCategory`](CatQuarium.Shop.Building.md#placeablecategory): The headings of the build menu, in the order shown.
- [`PlaceableSO`](CatQuarium.Shop.Building.md#placeableso): Something a player can place from the build menu.
- [`PlacedItem`](CatQuarium.Shop.Building.md#placeditem): Lets a placed object say which item of the build menu it is.
- [`PlacementPreview`](CatQuarium.Shop.Building.md#placementpreview): A see-through copy of what is about to be placed, coloured by whether it may go there, with an arrow along its forward direction.
- [`PlayerBuilder`](CatQuarium.Shop.Building.md#playerbuilder): A player's building: placing what was chosen in the build menu, moving what is already built and selling it.
- [`ReservedSpot`](CatQuarium.Shop.Building.md#reservedspot): Marks a surface collider that takes one thing, set down at its middle and turned to match it.
- [`ShelfItem`](CatQuarium.Shop.Building.md#shelfitem): Remembers, on the host, which shelf an item stands on.
- [`ShelfSlot`](CatQuarium.Shop.Building.md#shelfslot): The aimable spot of one shelf slot.
- [`TankShelf`](CatQuarium.Shop.Building.md#tankshelf): A shelf with a fixed set of slots, each holding one item.
- [`WallItemSO`](CatQuarium.Shop.Building.md#wallitemso): Something hung on a wall, such as a poster.
- [`WallPlace`](CatQuarium.Shop.Building.md#wallplace): Where things may be hung.

## [CatQuarium.Shop.Checkout](CatQuarium.Shop.Checkout.md)

- [`CounterItem`](CatQuarium.Shop.Checkout.md#counteritem): One of a customer's goods.
- [`CurrencySO`](CatQuarium.Shop.Checkout.md#currencyso): What each note and coin looks like.
- [`Till`](CatQuarium.Shop.Checkout.md#till): A placed cash register, where customers queue and pay.
- [`TillCounter`](CatQuarium.Shop.Checkout.md#tillcounter): What can be seen at a till on every machine: the customer's money on the counter, the drawer, change laid out and the screen.
- [`TillPanel`](CatQuarium.Shop.Checkout.md#tillpanel): The local player at a till: the camera moves over the counter, and the cursor picks up money and gives change.
- [`TillSale`](CatQuarium.Shop.Checkout.md#tillsale): One payment at a till: which of the customer's notes and coins are in the drawer, and the change laid out.
- [`TillScreen`](CatQuarium.Shop.Checkout.md#tillscreen): The register's screen: what is being rung up, what has been paid and what change is due.
- [`TillTarget`](CatQuarium.Shop.Checkout.md#tilltarget): Something the cashier can click at a till.
- [`TillTargetKind`](CatQuarium.Shop.Checkout.md#tilltargetkind)

## [CatQuarium.Shop.Cleaning](CatQuarium.Shop.Cleaning.md)

- [`DirtHud`](CatQuarium.Shop.Cleaning.md#dirthud): Warns on screen when the shop floor is dirty enough to matter.
- [`DirtLevel`](CatQuarium.Shop.Cleaning.md#dirtlevel): How dirty the floor is overall.
- [`DirtSO`](CatQuarium.Shop.Cleaning.md#dirtso): How customers dirty the shop floor, how it is cleaned and what dirt does.
- [`DirtSpot`](CatQuarium.Shop.Cleaning.md#dirtspot): One machine's picture of a patch of dirt, which can be aimed at and swept.
- [`DirtSpotData`](CatQuarium.Shop.Cleaning.md#dirtspotdata): One patch of dirt on the shop floor, as every machine knows it.
- [`DirtTracker`](CatQuarium.Shop.Cleaning.md#dirttracker): A customer's muddy paws: now and then, as it walks around indoors, it leaves some dirt behind.
- [`DustBin`](CatQuarium.Shop.Cleaning.md#dustbin): A bin that swept-up dirt goes in.
- [`PlayerBroom`](CatQuarium.Shop.Cleaning.md#playerbroom): A player sweeping: the owner holds the button on a patch, then the host checks it, takes it off the floor and puts it in the player's dustpan, which has to be emptied in the dustbin.
- [`PlayerDustpan`](CatQuarium.Shop.Cleaning.md#playerdustpan): The dirt a player has swept up and not yet thrown out.
- [`ShopDirt`](CatQuarium.Shop.Cleaning.md#shopdirt): The dirt on the shop floor, shared by everyone.

## [CatQuarium.Shop.Computer](CatQuarium.Shop.Computer.md)

- [`ComputerDesktop`](CatQuarium.Shop.Computer.md#computerdesktop): What the monitor shows: a desktop of apps for the local player using it, and otherwise a screensaver.
- [`ComputerPanel`](CatQuarium.Shop.Computer.md#computerpanel): The local player sitting at the computer: the camera moves up to the monitor and the cursor works its desktop.
- [`ComputerTerminal`](CatQuarium.Shop.Computer.md#computerterminal): The backroom computer.

## [CatQuarium.Shop.Customers](CatQuarium.Shop.Customers.md)

- [`Customer`](CatQuarium.Shop.Customers.md#customer): One cat out shopping.
- [`CustomerDisplay`](CatQuarium.Shop.Customers.md#customerdisplay): What can be seen of a customer on every machine: the bubble over its head, and its goods in its paws or on the counter.
- [`CustomerSO`](CatQuarium.Shop.Customers.md#customerso): Who comes shopping, how often, and how much they will put up with.
- [`CustomerSpawner`](CatQuarium.Shop.Customers.md#customerspawner): Sends customers up the street while the shop is open, with a register and something to sell.
- [`CustomerStep`](CatQuarium.Shop.Customers.md#customerstep): What a customer is doing, as far as other players need to know.
- [`FishPreference`](CatQuarium.Shop.Customers.md#fishpreference): What matters to a customer asking for advice.
- [`Goods`](CatQuarium.Shop.Customers.md#goods): Something a customer has taken but not yet paid for.
- [`GoodsStage`](CatQuarium.Shop.Customers.md#goodsstage): Where an item a customer has chosen is on its way through the till.
- [`HandOverPanel`](CatQuarium.Shop.Customers.md#handoverpanel): Serves a waiting customer at the glass.
- [`Progress`](CatQuarium.Shop.Customers.md#progress): How a step of a visit is going.
- [`Remark`](CatQuarium.Shop.Customers.md#remark): Something a customer has to say.
- [`ShopWares`](CatQuarium.Shop.Customers.md#shopwares): What stands on the shop floor, as a customer finds it.
- [`ShoppingRules`](CatQuarium.Shop.Customers.md#shoppingrules): A customer's decisions, apart from the walking about.
- [`Want`](CatQuarium.Shop.Customers.md#want): One thing a customer wants.
- [`WantState`](CatQuarium.Shop.Customers.md#wantstate): Where a customer has got to with one thing it wants.

## [CatQuarium.Shop.Customers.Nodes](CatQuarium.Shop.Customers.Nodes.md)

- [`CarryOnAction`](CatQuarium.Shop.Customers.Nodes.md#carryonaction): Customer graph node: carry on.
- [`ChooseWantsAction`](CatQuarium.Shop.Customers.Nodes.md#choosewantsaction): Customer graph node: choose wants.
- [`CustomerAction`](CatQuarium.Shop.Customers.Nodes.md#customeraction): A node of the customer graph.
- [`EnterShopAction`](CatQuarium.Shop.Customers.Nodes.md#entershopaction): Customer graph node: enter shop.
- [`GiveUpAction`](CatQuarium.Shop.Customers.Nodes.md#giveupaction): Customer graph node: give up.
- [`GoToWantAction`](CatQuarium.Shop.Customers.Nodes.md#gotowantaction): Customer graph node: go to want.
- [`HasGoodsAction`](CatQuarium.Shop.Customers.Nodes.md#hasgoodsaction): Customer graph node: has goods.
- [`LeaveAction`](CatQuarium.Shop.Customers.Nodes.md#leaveaction): Customer graph node: leave.
- [`NextWantAction`](CatQuarium.Shop.Customers.Nodes.md#nextwantaction): Customer graph node: next want.
- [`PayAction`](CatQuarium.Shop.Customers.Nodes.md#payaction): Customer graph node: pay.
- [`QueueAtTillAction`](CatQuarium.Shop.Customers.Nodes.md#queueattillaction): Customer graph node: queue at till.
- [`SkipWantAction`](CatQuarium.Shop.Customers.Nodes.md#skipwantaction): Customer graph node: skip want.
- [`TakeProductAction`](CatQuarium.Shop.Customers.Nodes.md#takeproductaction): Customer graph node: take product.
- [`UnloadAction`](CatQuarium.Shop.Customers.Nodes.md#unloadaction): Customer graph node: unload onto counter.
- [`WaitForFishAction`](CatQuarium.Shop.Customers.Nodes.md#waitforfishaction): Customer graph node: wait for fish.
- [`WaitForScanningAction`](CatQuarium.Shop.Customers.Nodes.md#waitforscanningaction): Customer graph node: wait for scanning.
- [`WantsFishAction`](CatQuarium.Shop.Customers.Nodes.md#wantsfishaction): Customer graph node: wants a fish.
- [`WantsProductAction`](CatQuarium.Shop.Customers.Nodes.md#wantsproductaction): Customer graph node: wants a product.

## [CatQuarium.Shop.Deliveries](CatQuarium.Shop.Deliveries.md)

- [`DeliveryBoard`](CatQuarium.Shop.Deliveries.md#deliveryboard): A board on the wall that posts delivery jobs.
- [`DeliveryJob`](CatQuarium.Shop.Deliveries.md#deliveryjob): A job on a board.
- [`DeliveryMarker`](CatQuarium.Shop.Deliveries.md#deliverymarker): Shows the courier where their parcel goes: a marker on the screen with the door's name and distance, held at the screen's edge while the door is out of view, and a pillar of light at the door.
- [`DeliveryPanel`](CatQuarium.Shop.Deliveries.md#deliverypanel): The screen of a delivery board: the jobs on it, each with its door, pay and time allowed.
- [`DeliveryRules`](CatQuarium.Shop.Deliveries.md#deliveryrules): The sums behind a delivery job.
- [`DeliverySO`](CatQuarium.Shop.Deliveries.md#deliveryso): Tuning for bicycle delivery jobs from the request board.
- [`DeliveryStop`](CatQuarium.Shop.Deliveries.md#deliverystop): A door in town that parcels go to.
- [`PlayerDeliveries`](CatQuarium.Shop.Deliveries.md#playerdeliveries): The job one player has taken.

## [CatQuarium.Shop.Economy](CatQuarium.Shop.Economy.md)

- [`BusinessAccount`](CatQuarium.Shop.Economy.md#businessaccount): The money the shop has, shared by everyone.
- [`EconomySO`](CatQuarium.Shop.Economy.md#economyso): The business's money: Fins.
- [`FinsHud`](CatQuarium.Shop.Economy.md#finshud): The business's balance, in the corner of the screen.
- [`ISellable`](CatQuarium.Shop.Economy.md#isellable): Something the players can put a price on.
- [`Money`](CatQuarium.Shop.Economy.md#money): Sums of money.
- [`PriceList`](CatQuarium.Shop.Economy.md#pricelist): The shop's prices, shared by everyone.
- [`PricePanel`](CatQuarium.Shop.Economy.md#pricepanel): Screen for setting the price of one kind of item.
- [`PriceTagGroup`](CatQuarium.Shop.Economy.md#pricetaggroup): The price tags of one thing in the shop, kept up to date with the price list.
- [`RunningCosts`](CatQuarium.Shop.Economy.md#runningcosts): What something adds to the shop's bills while the shop has it.

## [CatQuarium.Shop.Expenses](CatQuarium.Shop.Expenses.md)

- [`Charges`](CatQuarium.Shop.Expenses.md#charges): The running costs of several things added together, in cents.
- [`ShopBills`](CatQuarium.Shop.Expenses.md#shopbills): Meters the shop's electricity and water through the day, and takes them with the rent when it ends.
- [`Usage`](CatQuarium.Shop.Expenses.md#usage): Electricity and water used so far in a day, in cents.

## [CatQuarium.Shop.Reputation](CatQuarium.Shop.Reputation.md)

- [`ReputationHud`](CatQuarium.Shop.Reputation.md#reputationhud): The shop's reputation as stars beside its balance.
- [`ReputationRules`](CatQuarium.Shop.Reputation.md#reputationrules): The sums behind reputation and decoration, apart from the shop they are about.
- [`ReputationSO`](CatQuarium.Shop.Reputation.md#reputationso): How the shop earns its reputation, what decorations add, and what both do to customers.
- [`ReputationSummary`](CatQuarium.Shop.Reputation.md#reputationsummary): The reputation and decoration bonus spelled out, with what they do to customers.
- [`ShopReputation`](CatQuarium.Shop.Reputation.md#shopreputation): What the town thinks of the shop, and how well it is decorated.
- [`StarRating`](CatQuarium.Shop.Reputation.md#starrating): Five stars in a row, filled from the left to show a score out of five.

## [CatQuarium.Shop.Staff](CatQuarium.Shop.Staff.md)

- [`HiringStage`](CatQuarium.Shop.Staff.md#hiringstage): How far the search for a worker has got.
- [`HiringState`](CatQuarium.Shop.Staff.md#hiringstate): The job listing, the applicant or the worker.
- [`ShopHiring`](CatQuarium.Shop.Staff.md#shophiring): The shop's job listing and hired worker, shared by everyone.
- [`Worker`](CatQuarium.Shop.Staff.md#worker): The hired cat.
- [`WorkerActivity`](CatQuarium.Shop.Staff.md#workeractivity): What the worker is doing, as everyone sees it.
- [`WorkerDisplay`](CatQuarium.Shop.Staff.md#workerdisplay): What can be seen of the worker on every machine: the bubble over its head, and the mop or sponge it works with.
- [`WorkerSO`](CatQuarium.Shop.Staff.md#workerso): Who answers a job listing, what they ask to be paid, and how they work.

## [CatQuarium.Shop.Stock](CatQuarium.Shop.Stock.md)

- [`CrateBin`](CatQuarium.Shop.Stock.md#cratebin): A bin that takes empty crates.
- [`DeliveryArea`](CatQuarium.Shop.Stock.md#deliveryarea): The backroom spots where ordered crates appear.
- [`DeliveryStatus`](CatQuarium.Shop.Stock.md#deliverystatus): Where an order of stock has got to.
- [`DeliveryTruck`](CatQuarium.Shop.Stock.md#deliverytruck): A delivery truck.
- [`PlayerCarrier`](CatQuarium.Shop.Stock.md#playercarrier): A player's handling of stock: ordering, carrying crates and filling shelves.
- [`PriceSpot`](CatQuarium.Shop.Stock.md#pricespot): Lets a stocked product shelf spot be priced.
- [`ProductCatalogSO`](CatQuarium.Shop.Stock.md#productcatalogso): Every product, and the crates they arrive in.
- [`ProductSO`](CatQuarium.Shop.Stock.md#productso): Something the shop sells from its shelves.
- [`ProductShelf`](CatQuarium.Shop.Stock.md#productshelf): A placed shelf of products.
- [`ShelfPriceTags`](CatQuarium.Shop.Stock.md#shelfpricetags): A price tag under each stocked spot of a product shelf.
- [`SpotStock`](CatQuarium.Shop.Stock.md#spotstock): Items of one product held together, in a crate or a shelf spot.
- [`StockCrate`](CatQuarium.Shop.Stock.md#stockcrate): A delivered crate.
- [`StockDelivery`](CatQuarium.Shop.Stock.md#stockdelivery): Ordered stock on its way.
- [`TruckRoute`](CatQuarium.Shop.Stock.md#truckroute): The truck's way in and out of the yard, as a list of steps: drive along the road, turn, reverse in; and later pull out, turn and drive off.
- [`TruckRoute.Step`](CatQuarium.Shop.Stock.md#truckroutestep): One leg: move to a point, or (speed 0) turn on the spot, ending facing a way.
- [`TruckSO`](CatQuarium.Shop.Stock.md#truckso): How the delivery truck behaves: when it comes, how it drives and how much it carries.

## [CatQuarium.Shop.Upgrades](CatQuarium.Shop.Upgrades.md)

- [`BusinessUpgrades`](CatQuarium.Shop.Upgrades.md#businessupgrades): The upgrades the shop owns, shared by everyone.
- [`PlayerUpgrades`](CatQuarium.Shop.Upgrades.md#playerupgrades): One player's own upgrades.
- [`UpgradeCatalogSO`](CatQuarium.Shop.Upgrades.md#upgradecatalogso): Every upgrade that can be bought.
- [`UpgradeGate`](CatQuarium.Shop.Upgrades.md#upgradegate): Shapes the shop to what the business owns: takes walls down, lights new rooms and opens floor to build on.
- [`UpgradeGate.Part`](CatQuarium.Shop.Upgrades.md#upgradegatepart)
- [`UpgradeHolder`](CatQuarium.Shop.Upgrades.md#upgradeholder): The upgrade levels of one owner, a player or the business.
- [`UpgradeKind`](CatQuarium.Shop.Upgrades.md#upgradekind): What an upgrade track improves.
- [`UpgradeScope`](CatQuarium.Shop.Upgrades.md#upgradescope): Who an upgrade belongs to.
- [`UpgradeTier`](CatQuarium.Shop.Upgrades.md#upgradetier): One purchase on a track.
- [`UpgradeTrack`](CatQuarium.Shop.Upgrades.md#upgradetrack): Upgrades of one kind, bought in order.
