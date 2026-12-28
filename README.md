# RimWorld Shooter Mastery Mod

[Changelog](CHANGELOG.md)

Мод для RimWorld 1.7 и [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended). Навык стрельбы наконец решает: боец с навыком 20 стреляет как спецназовец, а не чуть лучше новичка.

- До 10 уровня всё как в Combat Extended.
- Выше 10 быстро падают раскачка, отдача и время прицеливания, точнее становится упреждение.
- С 15 уровня боец умеет перезаряжаться на бегу.
- Перезарядку на бегу можно выключить или подстроить ползунком в настройках мода.
- Действует на всех людей, включая врагов.

**Установка:** скопируйте мод в папку `RimWorld/Mods/ShooterMastery` и включите его ниже Harmony и Combat Extended.

---

A mod for RimWorld 1.7 and [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended). Shooting skill finally matters: a level 20 shooter fights like special forces, not like a slightly better rookie.

- Up to level 10 everything works as in Combat Extended.
- Above level 10 sway, recoil and aiming time drop quickly, and target leading improves.
- From level 15 shooters can reload on the move.
- Reloading on the move can be turned off or tuned with a slider in the mod settings.
- Applies to all humans, enemies included.

**Installation:** copy the mod to `RimWorld/Mods/ShooterMastery` and enable it below Harmony and Combat Extended.

---

## Build

.NET SDK 10, `CombatExtended.dll`:

```
cd Source
dotnet build -c Release -p:CEAssembly=<path to CombatExtended.dll>
```
