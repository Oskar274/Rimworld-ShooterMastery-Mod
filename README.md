# RimWorld Shooter Mastery Mod


[Changelog](CHANGELOG.md)

Мод для RimWorld 1.7 і [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended). Навичка стрільби нарешті вирішує: боєць із навичкою 20 стріляє як спецпризначенець, а не трохи краще за новачка.

- До 10 рівня все як у Combat Extended.
- Понад 10 швидко зменшуються розгойдування, віддача й час прицілювання, точнішим стає випередження.
- З 15 рівня боєць уміє перезаряджатися на бігу.
- Перезаряджання на бігу можна вимкнути або підлаштувати повзунком у налаштуваннях мода.
- Діє на всіх людей, зокрема ворогів.

**Встановлення:** скопіюйте мод у теку `RimWorld/Mods/ShooterMastery` і ввімкніть його нижче Harmony та Combat Extended.

---

A mod for RimWorld 1.7 and [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended). Shooting skill finally matters: a level 20 shooter fights like special forces, not like a slightly better rookie.

- Up to level 10 everything works as in Combat Extended.
- Above level 10 sway, recoil and aiming time drop quickly, and target leading improves.
- From level 15 shooters can reload on the move.
- Reloading on the move can be turned off or tuned with a slider in the mod settings.
- Applies to all humans, enemies included.

**Installation:** copy the mod to `RimWorld/Mods/ShooterMastery` and enable it below Harmony and Combat Extended.

---

Мод для RimWorld 1.7 и [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended). Навык стрельбы наконец решает: боец с навыком 20 стреляет как спецназовец, а не чуть лучше новичка.

- До 10 уровня всё как в Combat Extended.
- Выше 10 быстро падают раскачка, отдача и время прицеливания, точнее становится упреждение.
- С 15 уровня боец умеет перезаряжаться на бегу.
- Перезарядку на бегу можно выключить или подстроить ползунком в настройках мода.
- Действует на всех людей, включая врагов.

**Установка:** скопируйте мод в папку `RimWorld/Mods/ShooterMastery` и включите его ниже Harmony и Combat Extended.

---

## Build

.NET SDK 10, `CombatExtended.dll`:

```
cd Source
dotnet build -c Release -p:CEAssembly=<path to CombatExtended.dll>
```
