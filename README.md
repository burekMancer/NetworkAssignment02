# Network Tank Arena

## Project Overview

The main focus of this project was to extend the existing multiplayer tank arena with a server-authoritative match lifecycle using Unity Netcode for GameObjects.

## How to Run

- Open the project in Unity 6.
- Enable a second player instance using Multiplayer Play Mode.
- Enter Play Mode and select Start Host in one instance and Start Client in the other.
- Ready up on both instances to begin the match.
- Enable the Network Simulator to test under impaired network conditions.

## Implemented Features

- Synchronized ready system and match phases.
- Synchronized countdown and match timer.
- Movement and shooting restrictions outside active matches.
- Disconnect handling and ready-state resetting.
- Rematch functionality.
- Projectile cleanup and damage counter resetting between matches.

## Authority and Synchronization

The server controls the match phase, validates player requests and determines when gameplay is allowed. Clients send requests through RPCs, while important gameplay state is synchronized using NetworkVariables.

The countdown and match timer use synchronized server timestamps instead of continuously replicating the remaining time.

## Networking Optimization

Originally, movement input RPCs were submitted approximately 20 times per second regardless of the match phase.

A client-side match phase check was implemented to prevent unnecessary input RPCs outside active gameplay. Server-side validation was retained to preserve authority.

An RPC counter was added to monitor input submissions. The optimization targets a reduction from approximately 20 RPCs per second to zero outside active gameplay, while maintaining the original update frequency during gameplay.

Match state references were also cached to avoid repeated scene searches.

## Network Testing

The project was tested under three network conditions:

- **Baseline:** Local connection without network impairment.
- **Home Broadband:** 32 ms packet delay, ±12 ms jitter and 2% packet loss.
- **Home Broadband with Congested Network:** Increased network impairment using Unity's built-in preset.

The game remained functional under impaired conditions. However, movement and shooting became noticeably delayed under the congested network preset.

## Troubleshooting

An issue was discovered when stopping and restarting the Host during an active match. The match state failed to initialize and Unity reported a MissingReferenceException.

The cause was that the original match state prefab reference was overwritten with an instantiated network object, which was destroyed when the session ended.

The solution was to preserve the original prefab reference and store the instantiated object in a separate variable.

## Limitations and Trade-offs

The implementation prioritizes server authority and consistent gameplay state over responsiveness.

Movement and shooting experience noticeable delays under high latency because client-side prediction and lag compensation were not implemented.

The RPC counter measures input RPC submissions rather than total network bandwidth. Tank positions are also not reset between rounds.