# Online matches

One against one, on Unity's services: **Lobby** keeps the rooms, **Relay** carries the messages between both players
(no open ports needed), **Netcode for GameObjects** runs on top. Players are anonymous; there is no account.
Free up to Unity's monthly allowance. No keys in the code: the project is the one linked in
`ProjectSettings` (`cloudProjectId`, owned by Joseph).

## Pieces (`Assets/Scripts/Online/`)
| File | Job |
|---|---|
| `Net/OnlineSession` | The only door: rooms, match, who left. The rest of the game talks only to this |
| `Net/RoomService` | Unity's services: sign in, list, create, join, leave |
| `Net/MatchLink` | The live connection: ordered messages, shared clock, detecting silence |
| `Net/MatchPacket` | The messages of a match and their validation |
| `Net/PageLife` + `Plugins/WebGL/OwrPageLife.jslib` | Hidden, closed or cut browser pages |
| `Net/LagProbe` | Lag measurement, only in builds with `-defines OWR_LAG_PROBE` |
| `Rooms/`, `RoomsUI`, `QuickStart*`, `MainMenuOnline` | Menu screens and starting the match |
| `GameSetupController` | The match: runners, countdown, result |

## How it works
1. Nothing connects until the player opens "Play Online". Solo games never connect.
2. A room is only an entry in Lobby. The Relay connection opens when the second player enters. So the host can leave
   the app to send the code: Relay forgets a silent device in about 10 s, the room lasts much longer.
3. Both connected for 1.2 s: the host says `Start`, both load the scene, both say `Ready`, the host sets the
   moment of the start on the shared clock.
4. Each device judges only its own crashes and says `Lost`. If both crash before hearing the other, both lose.
5. "Play now" enters the oldest room or opens one. Two at the same moment open one each; the newer one moves by itself.

## Rules
- `OnlineRules.NetworkVersion`: raise it when an old and a new build cannot play together (messages, room properties).
  Not on every release. Web and Android must be published together when it changes.
- Never reorder `MatchMessage` or `MatchPower`: the numbers travel.
- Everything that comes from the rival is checked in `MatchPacket.TryRead` or `GameSetupController.OnMessage`.
- Character ids (`chr_*`) and the power name `mud` travel or are saved: do not rename them.

## Leaving and coming back
| Case | What happens |
|---|---|
| Rival closes the game | Notice and win (or menu, before the race starts) |
| Own network lost | "CONNECTION LOST" and menu; the rival wins after about 10 s of silence |
| Another browser tab in front | Connection kept, own race paused, up to 60 s |
| Phone app or page in the background | Up to 10 s goes on; longer ends the match |

## Test
Web, two browsers against the real services: `node owr_unity.mjs <build folder> <port> [cases]` (kept with Alejandro's
test tools, outside the repo). In the Editor: Multiplayer Play Mode, each virtual player gets its own identity.
Trial build: `Unity -batchmode -quit -buildTarget WebGL -executeMethod BuildWebGL.Build -buildOutput <folder>`.
