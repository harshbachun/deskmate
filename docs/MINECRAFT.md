# Minecraft Map widget

The **Minecraft Map** widget shows a live map of the Minecraft world you are playing: the terrain around you, where you
are and which way you face, and your Xaero's Minimap waypoints. You can drag, pinch, zoom, follow the player and turn the
map with the player.

The map is drawn by **Live Map**, a client-side Fabric mod for Minecraft (26.4). While the game runs, the mod serves the
map on the PC at `http://127.0.0.1:8686`. DeskMate passes it to the phone over the link the phone already uses (USB or
paired Wi-Fi), so the phone needs no extra port, firewall rule or adb command.

## Set up

1. Install Fabric Loader, Fabric API and the Live Map mod (`livemap-<version>.jar` in `.minecraft/mods`). Xaero's Minimap
   is optional: with it installed, its waypoints show on the map too.
2. In DeskMate's settings, make a new page and pick the **Minecraft Map** template, or add the **Minecraft Map** widget
   (Web & data) to a page of your own. It fits best at full size, 12 × 6.
3. Start Minecraft and join a world. The page shows the map within a few seconds. While the game isn't running it says
   **Start Minecraft with the Live Map mod**.

## Options

| Option | What it does |
|---|---|
| Turn the map with the player | The map rotates so that up is the way you face. Off: north is always up. |
| Show the side panel | World, dimension, coordinates, waypoints and the follow / rotate / zoom buttons. Off: the map alone. |

On the map page a swipe moves the map, not the page: use the page dots or the volume keys to change pages.

## How it works and what it can reach

- The agent relays only the Live Map viewer's own paths (`/api/minecraft/`, `index.html`, `manifest.json`, `api/state`
  and `tile`), only with GET, and only to `127.0.0.1:8686`. It is not a general proxy.
- On the phone the map runs in a sandboxed frame with its own (opaque) origin: it cannot reach the panel, the phone or
  any other part of the agent's API, and the app lets it read only `/agent/api/minecraft/`.
- The frame is loaded only while its page is on screen, so other pages don't poll the PC.
- The map tiles are drawn on the PC from the chunks your game has loaded. Nothing is sent anywhere else.
