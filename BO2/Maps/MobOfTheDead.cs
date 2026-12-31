// Mob of the Dead: every place, name and roll the tool knows. MapDef.cs explains the lines.
// Checked in 80 loads of the real game, solo. Spawn, character, box, drop cycle, first Brutus, Acid Gat and shield parts were
// right in all of them. Key side and Nixie code depend on the first door: opening it takes two rolls, one for each of its two
// leaves, and the key is picked 1.05 s after you get control. While you die at the start the game skips the price, so the door
// is free until 1.3 s after your body appears. The logs show it opened at 0.4 to 0.95 s after control in 16 loads
// at spawns 4, 7 and 8, and key and code were the ones with these two rolls in 15 of them. At spawn 5 the body comes 0.9 s before
// control: no load there had the door open before the key was picked.
// "door": the chance that it was opened before the key, for each spawn. At 4, 5, 7 and 8 the tool takes it for granted that you do
// that, so 90 is a choice, not a measurement: the rest keeps a seed alive if you were late. The other shares are the frames at
// which it opened in the first 5 logged loads, evened out.
// "body": the third number is a second moment at which the body can come, seen or needed in 5 loads at spawns 4 and 7. For
// spawn 8 it is a guess. No load started at spawn 10, so its number is an estimate.
// "first": opened before the body appears, the door puts more path points around it: 31 rolls instead of 13 at spawn 4 and 30 at
// spawn 8, counted in 4 and 2 loads, the same number each time. The door opened 0.3 to 0.35 s after control at spawn 4 and 0.05 to
// 0.1 s at spawn 8. Before 0.3 s at spawn 4 a wobble would come after the door, and the code would often be another one. At spawn 7
// it was never seen, and at spawn 5 the body comes before you get control.
// "main": what you do on purpose: 2 at spawns 4 and 8, 1 at 7. At 5 it is 1 as well because the player asked for it. The logs say 0
// there: in 19 of 20 loads the door was still shut and the code was the one without it.
// Not checked: where the box goes after its first places.

public static class MobData {
    public const string Data = @"
map mob|Mob of the Dead|0|80 loads, door opened early
assume 4 5 7 8|key 0
people Finn|Sal|Billy|Arlington
join 0 0
floor -1920|5056|96|98|fZNPaBNREMZn327WTVftNm5KU6wuoqAVoWpvYniYCClSiLaWgtBW1KIg0oOooDRTyUW85KCS40KlWAUNHiQe1D0I9lQUggbEeqnSkxTEEKM2bpJ9fw7VPf2YnTczfN8MbNwN/NNQY2jpW3m42O6GGL+yLR5/b6YJ45695xTGX7bM6IwndeDxBdtnbJWaIAZhbOlUcddaOYYdPuDkg7K37qRM9jgVPuJIk0Y4GgM9nLMDYjqY6eT4AGKca7rB2SmKdI8IJajucXZfI39AkW7jCiVcm9e5CGI4KtAiov6KaYuZ/4gfNyDKGTtEPlj/YFQFp8n6OWmJcxJ3nZY0TArW81Ic1m98Xm7QJfF+ifeIJMxx9vQIf9DndXRzqeg8jx/FSJxJ7mAyHzjvQunQYebMztynWG/AirZ6NcF42Ah6GZRotnY2sEXRclEbGvYVp5XlfqMhhdMGSG5Xv41PGw1WoTzy/PH9cvxCG3j7yNvPlReWQw3AQTUd+/2sdmaoCk6YWN1aobeuhoCGAdqJ+/CDrzw1iWXj0x0riWU/rpbrlfra0NgboP7K/5wr1cipJ/5EV8zMj4/3opdC4Bkq/pqrvIxnNviDqL7xq5MHHy01Z41kTyzuCrSf2lQntdnNDbw87iYXr89Xm/FR9yvCbEvcsakUZkYat+X21bd/hxBt3hkdRUSg7OYKNwMbBwmWgl1ZGFY73WxgAKjeO3ahheMn+V7238VrzJkJlHw/pogtFkcCjistgSNyKEiM8hb/n/8C
pane 800 10510 960 10680|Olympia end
pane 1930 10390 2090 10600|M14 end
spawn 861 10543 0 2|907 10605 0 1|862 10629 0 1|2035 10565 180 1|2043 10421 180 2|1963 10493 180 2|2037 10509 180 1|2049 10569 180 2|867 10653 0 2|853 10588 0 2
mark 2109 10470 M14|329 10569 Olympia|1934 9497 MP5|-318 6569 MP5|-1408 5870 Thompson|-1071 9346 Uzi|3377 9684 Uzi|-330 7916 Uzi|601 9407 870|1761 9018 870|815 9482 B23R|474 6639 Jug|3988 9524 Deadshot|-461 8647 Speed Cola|1185 9671 Electric Cherry|326 9144 Double Tap|423 6236 workbench|3363 9399 workbench|1335 9733 workbench|3298 9664 plane|-780 9002 box|2800 10032 box|3120 9457 box|-359 5385 box|263 9616 box
deck Nuke|Insta-Kill|Max Ammo|Double Points|?Fire Sale
item box|Box|qmr|-780 9002:Warden's Office|2800 10032:Cafeteria|3120 9457:Roof|-359 5385:Docks|263 9616:Citadel Tunnels
start box 0 1
item case|Acid case|qmr|1028 9053:barber side:cell block level, below the barber door?|1666 9227:showers side:cell block level, by the shower door?|418 10109:library side:near the library door?
item fuse|Acid fuse|qmr|-531 8816:Speed Cola:Warden's Office, by Speed Cola|-1043 9450:Uzi:Warden's Office, by the Uzi|-784 9162:box:Warden's Office, by the box
item drop|First drop|qmf
item drop2|Second drop|qfs
item n1|Nixie digit 1|qm|0|1|2|3|4|5|6|7|8|9
item n2|Nixie digit 2|qm|0|1|2|3|4|5|6|7|8|9
item n3|Nixie digit 3|qm|0|1|2|3|4|5|6|7|8|9
item key|Master key|m|2210 9580:shower side:shower side, by the Cafeteria|-438 9044:Warden's Office side:Warden's Office side
item dolly|Shield dolly|mr|-412 5613:docks box:docks, by the box|-832 5587:docks, middle:docks, west of the box?|-1139 5294:docks, far west:docks, far west?
item sdoor|Shield door|mr|-643 7058:W of the 1500 doors:west of the 1500 doors above the docks?|21 7664:Citadel Tunnel Uzi:tunnel by the Uzi, above the docks?|523 8582:spiral stairs:citadel spiral stairs
item clamp|Shield clamps|mr|-5 6933:E of the 1500 door:just east of the 1500 door?|104 6950:further E, to Jug:further east, towards Jug?|-220 6318:docks MP5:by the MP5 above the docks|-394 6812:between the doors:between the two 1500 doors?
item blood|Acid blood|mr|2984 9262:roof side box:by the upstairs infirmary box?|3096 9824:infirmary Uzi:near the infirmary Uzi?|3256 9268:upstairs workbench:by the upstairs workbench?
item brutus|First Brutus|m|round 5|round 6|round 7
row Box starts at|box
row Then moves to|>box
row First drops|>drop
gap
row Nixie code|n1,n2,n3
row Master key|key
gap
row Acid case|case
row Acid fuse|fuse
row Acid blood|blood
gap
row Shield dolly|dolly
row Shield door|sdoor
row Shield clamps|clamp
gap
row Brutus roll|brutus
roll spawn 34; to 2; box; deck; to 31; pick brutus; to 49; pick dolly; pick sdoor; pick clamp; pick case; pick fuse; pick blood
body 22/0 23/0 21/0 13/8/4 12/0 14/0 12/3/0 13/3/7 21/0 21/0?
door 3 3 3 90 90 3 90 90 3 3|2|4 10|8 35|12 25|16 30
first 0 0 0 31/7/8 -1 0 0 30/2/2 0 0|85
main 0 0 0 2 1 0 1 2 0 0
roll wobble 0 5 9 21; pick key; nixie n1

";
}
