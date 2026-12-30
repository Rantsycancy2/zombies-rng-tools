// Mob of the Dead: every place, name and roll the tool knows. MapDef.cs explains the lines.
// NOT CHECKED IN THE GAME YET. Where the roll positions come from: only the order of the random calls in
// the map's scripts, counted by hand. No load of the real game has confirmed them so far.

public static class MobData {
    public const string Data = @"
map mob|Mob of the Dead|0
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
item drop|First drop|qm
item n1|Nixie code|qmu|0|1|2|3|4|5|6|7|8|9
item n2|Nixie digit 2|qmu|0|1|2|3|4|5|6|7|8|9
item n3|Nixie digit 3|qmu|0|1|2|3|4|5|6|7|8|9
item key|Master key|mru|2210 9580:cafeteria side:pulley by the Cafeteria|-438 9044:Warden's side:pulley by the Warden's Office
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
roll wobble 0 5 9 20; pick key; nixie n1

";
}
