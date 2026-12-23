# 🐉 Dragon Gold Run

2D platformer made with **Unity** in which you collect gold, stomp enemies and dodge a dragon's fireballs. It has online accounts, cloud saves, a global ranking and a **1v1 multiplayer race** over the local network.

<p>
  <img src="https://img.shields.io/badge/Unity-2022.3_LTS-000000?style=for-the-badge&logo=unity&logoColor=white" alt="Unity 2022.3" />
  <img src="https://img.shields.io/badge/C%23-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Unity_Transport-Multiplayer-4285F4?style=for-the-badge" alt="Unity Transport" />
  <img src="https://img.shields.io/badge/PHP_%2B_MySQL-API-777BB4?style=for-the-badge&logo=php&logoColor=white" alt="PHP + MySQL" />
</p>

> DAM class project (2025–2026).

---

## 🎮 Gameplay

- **Goal:** collect **40 coins**. Coins respawn in waves when you clear them.
- **Enemies:** jump on top of them to defeat them; touching them from the side costs a life.
- **Dragon:** flies across the sky and drops fireballs.
- **Lives:** 3 per run, with knockback and a short invulnerability window after each hit.
- **Levels:** Level 1 and Level 2. Reaching 40 coins in a level unlocks the next one.

### Controls

| Key | Action |
|---|---|
| `←` `→` / `A` `D` | Move |
| `Space` | Jump (double jump, hold for a higher jump) |
| `G` | Save the game to the cloud (single player) |
| `C` | Load the last save (single player) |

Movement includes coyote time, jump buffering and squash-and-stretch, plus screen shake and a red flash when you get hit.

## ✨ Features

| | |
|---|---|
| 🔐 **Accounts** | Register and log in against a PHP + MySQL API |
| 💾 **Cloud saves** | Saves player position, lives, coins, enemies and dragon; pick any previous save from a list |
| 🏆 **Ranking** | Global top players by coin record |
| 🔓 **Progression** | Unlocked levels and coin record are synced to your account |
| 🌐 **Multiplayer** | Host/client race over LAN with Unity Transport: first to 40 coins wins, or be the last one standing |
| 🔊 **Settings** | Music on/off, remembered between sessions |

## 🏗️ Architecture

```
Assets/Assets/
├── Scenes/                MainMenu, Level1, Level2, LevelMultiPlayer
├── Script_personaje.cs    Player: movement, game feel, lives, save/load
├── GameManager.cs         Persistent singleton: user session, progress, record, settings
├── MenuManager.cs         Main menu, level select, save list and ranking
├── AuthManager.cs         Login and registration (HTTP)
├── SistemaGuardado.cs     Cloud save/load/list (HTTP + JSON)
├── ApiConfig.cs           Base URL of the web API
├── GestorXarxa.cs         Multiplayer: host/client, state sync, messages
├── MonedasManager.cs      Coin waves, counter and win condition
├── GeneradorEnemigo.cs    Enemy spawner
├── Enemigo.cs / DragonFly.cs / Fireball.cs   Enemies and dragon
└── CameraShake.cs, TitleScaler.cs, SlotUI.cs, ControladorMusicaLocal.cs …
```

**Multiplayer protocol.** Peers exchange small text messages (`POS`, `ENEM`, `DRAGS`, `COIN`, `HIT`, `KILL_ENEM`, `RIVAL_MORT`, `VICTORIA`) about 20 times per second. The host is the authority for enemies and the dragon, and the client interpolates their positions. Positions are sent unreliably (a lost one is corrected by the next), while coins, hits, kills and the result use a reliable channel. Numbers always use a `.` decimal separator, so players with different system languages can play together.

## 🚀 Run it

1. Install **Unity 2022.3.25f1** (or any 2022.3 LTS) from Unity Hub.
2. Clone this repository and open the folder in Unity Hub (*Add project from disk*).
3. Open `Assets/Assets/Scenes/MainMenu.unity` and press **Play**.

### Web API (accounts, saves and ranking)

The game expects a PHP API at `http://localhost/juego_api/`, for example with XAMPP. To use another server, change `BaseUrl` in `ApiConfig.cs`: login, saves and ranking all read it from there. Endpoints used:

`registro.php` · `login.php` · `guardar_partida.php` · `cargar_partida.php` · `listar_partidas.php` · `actualizar_score.php` · `actualizar_nivel.php` · `ranking.php`

Without the API you can still play the levels; accounts, cloud saves and the ranking won't be available.

### Multiplayer

1. Open the multiplayer scene on two computers on the same network.
2. One player presses **Host**. The other types the host's IP and presses **Client**. The game uses port `5701`.

## 🔧 2026 clean-up

- Fixed a duplicated method that stopped the project from compiling
- Brought back single-player mode: after the multiplayer update, coins, enemies and the dragon only started in network games
- Made the multiplayer sync more robust and added a proper win/lose screen
- Coins, hits and the final result can no longer get lost on the network, which could leave one player without the win/lose screen
- If the rival leaves mid-game, the player who stays wins right away. A third player can't take the rival's place.
- `ApiConfig.cs` now also changes the server for login, registration and ranking (they had their own fixed address)
- Saving during GAME OVER created a save with 0 lives that made you immortal, and saving just after killing the enemy left the level without enemies
- Removed a 29 MB outdated `Assets.zip` backup and the Visual Studio cache from the repo
