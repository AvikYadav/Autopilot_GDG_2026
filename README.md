# AutoPilot | GDG Shunya 2026

AutoPilot was an event under **GDG Shunya 2026**, with **more than 100 teams participating**. This repository brings together the Unity game, event documentation, builds, photos, and videos, and records my contributions to the event.

## My role

I'm **Avik Yadav**, and I was part of both the **event management team** and the **development team**.

I was fully responsible for developing the **Unity game from scratch**. My development work covered the game's implementation, from the battlefield and combat systems to the interface, backend communication, and WebGL build.

Alongside development, I contributed as a member of the event management team. This repository is a record of that experience: building the game and being part of the team behind an event attended by 100+ teams.

## The game behind the event

AutoPilot is a lane-based auto-battler built in **Unity 6.1**. Teams' defence placements and agent decisions feed into a battle that runs automatically. The game communicates with the event's backend to load a team's setup, request reinforcement decisions during a run, and report the results.

The Unity game was my responsibility within the wider event system. The event also involved backend services, an SDK, and agent workflows, described in the supporting documentation.

Some of the systems I implemented in the Unity game include:

- Grid-based defence placement and enemy wave spawning.
- Defence and enemy combat, projectiles, health, and win/loss handling.
- Backend integration for team setup, reinforcement decisions, and results reporting.
- Menus, battle UI, animations, and CRT/VHS visual effects.
- WebGL builds for running the game in a browser.

For setup instructions and implementation details, see the [Unity project README](unity_files/AutoPilot_GDG/README.md).

## Event memories

![The AutoPilot development team](event%20media/development%20team.jpeg)

[More team photos and event footage](event%20media/) · [Full system walkthrough](event%20media/full%20system%20run%20through.mp4)

## Explore the repository

| Folder | Contents |
| --- | --- |
| [Unity project](unity_files/AutoPilot_GDG/) | Game source, scenes, assets, project settings, and technical documentation. |
| [WebGL build](build_Webgl/) | Packaged browser build of the game. |
| [Event documentation](event%20docs/) | Player reference, integration quickstart, and the SDK executable included in this compilation. |
| [Event media](event%20media/) | Team photographs, event footage, and a full system walkthrough. |

### Useful links

- [Player guide: defences, enemies, and battlefield rules](event%20docs/playerGuide.md)
- [Event system quickstart](event%20docs/QUICKSTART.md)
- [Unity setup and technical guide](unity_files/AutoPilot_GDG/README.md)

The system quickstart documents the wider event stack and references components maintained outside this repository.

## Acknowledgements

AutoPilot was brought together by the GDG Shunya 2026 event team, fellow developers, and the 100+ teams who participated. This compilation highlights my Unity development and event management contributions within that shared effort.

The Unity project also includes third-party assets and packages; their authors retain credit for those resources.
