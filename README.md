# Rail shooter 3D — VJ (FIB/UPC)

Rail shooter en 3D fet amb Unity 6 (URP). Escenes: **Menu → Game → Credits → Menu**.

## Controls

| Acció | Tecla |
|---|---|
| Moure la nau | WASD (o fletxes) |
| Apuntar | Ratolí |
| Làser (mantenir) | Clic esquerre |
| Bomba | Clic dret |
| Barrel roll (invulnerable) | Q / E |
| Pausa / tornar al menú | Esc |
| Saltar a inici / checkpoint 1 / checkpoint 2 / boss | 0 / 1 / 2 / 3 |

## Estructura

```
Assets/
  Art/            Materials, models, textures, malles i skybox
  Audio/          Music/ i Sfx/ (efectes sintetitzats)
  Prefabs/        Player, Enemies, Projectiles, Pickups, Level, Fx, Menu
  Scenes/         Menu, Game, Credits
  Scripts/
    Core/         GameManager, GameSession, GameEvents, AudioManager, SceneFader, CameraShake
    Player/       PlayerShip (moviment, apuntat, barrel roll), PlayerWeapons, PlayerStats, RailCamera
    Combat/       Health, Projectile, Bomb, ContactDamage, HitFlash, interfícies
    Enemies/      EnemyFighter, EnemyTurret, EnemyRammer, BossController, EnemyGun
    Level/        RailController, LevelLayout (disseny), LevelDirector (spawns), obstacles, checkpoints
    Pickups/      SupplyRing, LaserUpgrade, BombPickup
    UI/           GameHUD, HudOverlay, PauseMenu, UiFactory
    Menu/, Credits/
```

## Arquitectura

- **Raïl**: `RailController` avança en Z a velocitat constant; la nau i la càmera en són fills,
  així el jugador només es mou en X/Y dins d'uns límits.
- **Nivell**: `LevelLayout` genera el nivell amb una llavor fixa (sempre és igual): tres trams
  separats per dos checkpoints i el boss al final (~5 min). `LevelDirector` instancia cada element
  quan el raïl s'hi acosta i `DespawnBehindRail` l'elimina quan queda enrere.
- **Estat de partida**: `GameSession` (checkpoint i nivell del làser) i `PlayerStats` (vides i bombes)
  són estàtics perquè sobrevisquin a la recàrrega de l'escena en reaparèixer.
- **Esdeveniments**: `GameEvents` desacobla la lògica (mort, checkpoint, boss) de la presentació (HUD, so).
- **Dany**: tot el que pot rebre mal implementa `IDamageable`; tot el que reacciona al contacte amb la
  nau implementa `IPlayerContact`. Els projectils fan *sweep* amb `SphereCast` per no travessar res.

Els models actuals són formes bàsiques (prefabs a `Prefabs/`): per canviar-los, substituïu el
fill visual de cada prefab sense tocar-ne els components de l'arrel.
