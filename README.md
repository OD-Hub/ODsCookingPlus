# OD's Cooking Plus
**Author:** OD Mods  
**Version:** 1.0.0  
**SMAPI:** 4.x  
**Game:** Stardew Valley 1.6

---

## What It Does

Every time you cook a recipe at the kitchen, a sequence of skill-based minigames kicks in before the food is added to your inventory. A **quantity selector** lets you choose how many to cook upfront — the minigames run once and the bonus applies to the whole batch. How well you perform directly affects the item's **energy and health restoration**, and perfect scores can permanently boost your **Max Energy**.

---

## Minigames

| Minigame | Mechanic | Controls |
|---|---|---|
| **Frying** | Keep temperature needle in the green sweet-spot zone | SPACE / Click to toggle heat |
| **Chopping** | Press when the sliding knife is over a highlighted zone | SPACE / Click to chop |
| **Bowl Assembly** | Click falling ingredients in the correct recipe order | Click |
| **Stirring** | Move mouse in circular motion inside the pot | Mouse movement |
| **Baking** | Press at the perfect moment as the baking bar fills | SPACE / Click to open oven |
| **Seasoning** | Tap to add seasoning; commit when the meter is in the green zone | SPACE to shake, E/Enter to commit |
| **Grinding** | Click ingredients in the correct order as they scroll past | Click |
| **Rolling** | Guide a rolling pin back and forth; press when over textured sections | A/D or ←/→ to move, SPACE to press |
| **Kneading** | Press when the sinusoidal marker is inside the narrowing sweet spot | SPACE |
| **Catching** | Move the pot left/right to catch falling ingredients | A/D or ←/→ |
| **Simmering** | Click when the temperature needle is in the ideal zone on a vertical gauge | Click |
| **Plating** | Drag ingredient sprites onto target circles on the plate | Drag & drop |

Different recipes trigger different combinations of minigames based on how they're cooked (60+ recipes mapped).

---

## Quantity Selection

When you cook, a quantity selector appears before the minigames:
- Click **+** / **-** buttons to adjust
- Type a number directly with **0–9** keys
- **Backspace** to clear, **Enter** to confirm, **Esc** to cook 1
- Extra batch ingredients are consumed from inventory after the minigames complete

---

## Scoring & Grades

| Grade | Score % | Effect |
|---|---|---|
| ⭐ Perfect | 100% | ×1.5 energy/health + permanent +Max Energy bonus |
| Great | 85%+ | ×1.25 energy/health |
| Good | 65%+ | ×1.10 energy/health |
| Okay | 45%+ | ×1.00 energy/health (base) |
| Poor | 25%+ | ×0.75 energy/health |
| Burnt | <25% | ×0.40 energy/health |

The **+Max Energy** bonus on Perfect cooks is permanent and stacks across multiple perfect cooks (configurable, default +10 per perfect). Bonus-grade foods also show **quality stars** (Silver, Gold, Iridium) as a visual indicator.

---

## Configuration

Open the in-game menu → Mod Options (requires [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098)):

- **Enable Minigames** – master on/off toggle
- **Difficulty Multiplier** – 0.5× (easier) to 3.0× (harder); affects speed and zone sizes
- **Perfect Gives Max Energy** – enable/disable the permanent bonus
- **Max Energy Bonus** – how much Max Energy a perfect cook adds (default 10)
- **Play Sounds** – toggle sound effects

You can also edit `config.json` directly in the mod folder.

---

## Installation

1. Install [SMAPI](https://smapi.io/) 4.x.
2. Drop the `ODsCookingPlus` folder into your `Mods` directory.
3. Launch the game via SMAPI.

---

## Compatibility

- Works with any mod that adds new cooking recipes — the system falls back to a sensible default minigame set for unrecognised foods.
- Compatible with cooking-skill mods; the edibility multiplier is applied on top of whatever base value the item has.
- Not compatible with mods that completely replace the cooking UI (e.g. mods that remove `CraftingPage` entirely).
- Requires SDV 1.6 / SMAPI 4.x.

---

## Credits

Made with ❤️ by **OD Mods**.  
Built on [SMAPI](https://smapi.io/) by Pathoschild.
