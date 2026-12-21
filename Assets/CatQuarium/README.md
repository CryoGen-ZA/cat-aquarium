# Fishing reserve

A nature reserve with an ocean, a river and a lake, a town next to it, a first-person controller and a fishing
minigame, playable in co-op over FishNet.

Open `Content/Scenes/FishingReserve.unity`, press Play and click **Host**. You start on Main Street facing the Fish Shop; walk
west to the end of the street and follow the dirt path through the reserve gate to reach the lake.

In the Editor, co-op runs over local Tugboat. Builds play online through Steam and EOS: hosting opens a lobby with a
join code, and friends join from Steam or with the code. To try EOS in the Editor, tick **Use Eos In Editor** on
`Content/Core/Net/Config/Coop`. Setup is in the Technical Document under Networking > Setting up Steam and EOS.

The game design and controls are in the [Game Design Document](../../docs/Cat-Quarium%20Game%20Design%20Document.docx). The
development notes and API reference are in the
[Technical Document](../../docs/Cat-Quarium%20Technical%20Document.docx).
