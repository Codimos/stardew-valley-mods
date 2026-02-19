# Time-Locked Valley

![A pixel art hedgehog head emerges from the ground and looks up at a hourglass-like totem.](extra/Logo.png)

**You are stuck in a time loop.**

Thankfully, the sun is not about to go supernova.

Pending a more interesting questline, you can craft Time Totems to get out of this predicament.

> Contributions are welcome !


## Features

- A **really chill** experience.
- Live perfect days like Bill Murray in Groundhog Day.
- Day will loop unless you don't want it to.
- You get to keep your stuff and progress.
- Compatible with `spacechase0.GenericModConfigMenu`. _(optional)_


## Contribute

### License

`CC0` on the art, `MIT` on the code.

SMAPI has its own license.
So does Stardew Valley.

> We are affiliated with neither.

### Translations

Edit the `JSON` files in the `i18n/` directory.

> Sorry about making you edit JSON, this choice for a format was made by SMAPI.
> Eventually someone will find us a Weblate instance for stardew mods that we can use.

### Code

Fork this mod, make your changes, submit a merge request.

> We're all in this together.

### Game Mechanics

If you want to make it more interesting to get Totems, please do so.  :)
We'll handle multiple gameplay modes using configuration options, if needed.


## Roadmap

- [x] Get the Time Loop to work
- [x] Create a Time Totem for going forward once
- [x] Create a Time Totem for going backwards once
- [x] Create a Time Totem for going somewhen else
- [x] Allow Host to use the Time Totems
- [x] Allow Farm Hands to use the Time Totems
- [x] Allow cumulative uses of the Time Totems
- [x] Create a Time Totem shop
- [x] Animate the Time Totem use
- [x] Totem Usage prompt:
  - [x] Use only one
  - [x] Use the whole stack
  - [x] Cancel
- [x] Totems crafting recipes

### Left to do

> I am running out of steam for this project, for now.
> It's actually already quite fun as-is ; we enjoyed playing a few hundred hours of it. 

- [ ] Groundhog NPC (partially done)
- [ ] Configure the Time Totem shop (partially done)
- [ ] Integrate the Time Totem shop
  - Wanted to use an NPC for this, but cannot find how to sanely let NPCs open shops
  - Also it's tricky to position the NPC in the world where it can always be accessed
  - The backwoods do change a lot in SVE
- [ ] NPC sends a mail after the first day loop?
- [ ] Record some stats:
  - [ ] Amount of cycles lived this day
  - [ ] Amount of cycles lived in total (like in Stats)
- [ ] Configuration for messing with Game's Stats for another experience
- [ ] Configuration for epilepsy prevention (no flashes)
- [ ] …


## Stuck ?

Enter these in the SMAPI console, to get Time Totems:

    player_add (O)Bioth.TimeLocked_TimeTotemForward 999
    player_add (O)Bioth.TimeLocked_TimeTotemBackward 999
    player_add (O)Bioth.TimeLocked_TimeTotemRandom 999




