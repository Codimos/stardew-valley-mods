# Time-Locked Valley

You are stuck in a time loop.

Thankfully, the sun is not about to go supernova.

Find the groundhog in the backwoods, it will help you.


## Features

- A **really** chill experience.
- Day will loop unless you don't want to.
- You get to keep your stuff, though.
- Compatible with `spacechase0.GenericModConfigMenu`.


## Contribute

### Translations

Edit the `JSON` files in the `i18n/` directory.

> Sorry about making you edit JSON, this bad choice for a format was made by SMAPI.
> Eventually someone will find us a Weblate instance we can use.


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
- [ ] Configure the Time Totem shop
- [ ] Integrate the Time Totem shop
- [ ] Wizard sends a mail after the first day loop?
- [ ] Record some stats:
  - [ ] Amount of cycles lived this day
  - [ ] Amount of cycles lived in total (like in Stats)
- [x] Totem Usage prompt:
  - [x] Use only one
  - [x] Use the whole stack (N)
  - [x] Cancel
- [ ] Configuration for epilepsy prevention (no flashes)
- [ ] …

## Stuck ?

Enter these in the SMAPI console: 

    player_add (O)Bioth.TimeLocked_TimeTotemForward 999
    player_add (O)Bioth.TimeLocked_TimeTotemBackward 999
    player_add (O)Bioth.TimeLocked_TimeTotemRandom 999




