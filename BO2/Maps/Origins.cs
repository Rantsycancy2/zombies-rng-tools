// Origins: every place, name and roll the tool knows. MapDef.cs explains the lines.
// NOT CHECKED IN THE GAME YET. Where the roll positions come from: only the order of the random calls in
// the map's scripts, counted by hand. No load of the real game has confirmed them so far.

public static class OriginsData {
    public const string Data = @"
map origins|Origins|0
people Dempsey|Nikolai|Richtofen|Takeo
join 0 0|1 0
floor -3328|-4032|108|152|jZVfaBxFHMd/O7fbbq6t3Zy7RiOWzZHg5kpoipyUSu1cmqtpFDqX7nglRNyKD4KoVQzxIXrTJm3PQCSmBKoPuo0ox4E2DxX64MNV/P90olEfW/BBi2LU0FpF4+zt7O6cTw5cuG8+95v5/X7z+/0GoLWYCdLSU5JgaSQpcqv8w6ws8DZZLcuCKLLKyQIGZOG1Idkpvy4T15KEIZOtMvIfk6zUtQOZJKqzV/0EDd93TxKXbR97M0Ej5fzeJEQ22q3GW2BrqpCc++GZvR2RaJR+3D8ohbGmx1a+C6QnTscsd0uPd9cA98Vo2a8jNUkgzeeT+3kF3ouRq1B6XAo5pz4QfbdAk1PPFLCTozT8a4Ra/8URUqAI3DBcCLq5YYwMJbkVHaQMEjAyPrgxsvknHSFn6IoitmfAsvyoGE2cNoITw5X+fueKIlw0a29d7npYoEHoP3p+THjPDtLGtV0PWSE6bqd6wUd7WgG4b2fcFNzh8/odhkYOUD/YCo/BKFHyd5ebYuaCZsOsrQP65HcYQS8j7JPyriL9Yx+mO+mkNl9nqexnGykd6VUMpfLQ0upLFYUe06im15nt2Jc02+9QMMabVa2z8iKeLFp0szrIWPbin58fyWSVrDe5r7C0tPHLX6lSpwfXurlba9e/0D9i6QxPO3HN6zdYF6GdAOPA2NMfbEtn6zUF1nYQerZZwa5VegQangr+3OLoPLtaBWiqjz64cWPCeqqP9gFMLV90TvzzDuLJUACbrmlhRA5QLsDJga7chpZRUFNksmxZzZ4mvfwMT9MPDZbLMidzBW0NWoFQWiB58uXUhS1BEqv6jL9Yu7SFtnK6+vp0nnxbYZ2BcL67F7HgugI0XsopQFDYcgzzAmO9PPFB3ZPdrfvkDRMg9lpYNa37IyD+OAHiscYFBcSIeIAaICNdRpD6n1Zt6CT/HiOTIyNCcDLoZl1CZoRsJm9oGphYEfJB8ZzFCGm345J7JJ4G4DkLMZrGpecjpHt3qrXZuPNmC8qhsbjzNlbw6Qid33SoND4m+gsdfPWNcQNHnWciQ/3t0+0h8u5nzDulCLQOlBI7/GW60cFdbyp6mHMTeOXvpqEbOOg+DwRS4WbFvLkaIb5Gu8SsUXkduP1RLHWDMIbEWT99tf4kFenIgF9ltRnhYamPftw78MJdLbVnHL5hd4uGxdt7+grv40K4xwQYRxs79N4woWOW6349XQyRibxN8Fz+cTHY1q1ifmkYiVeouZ9XnXiYiNlRtM7o6/MtpK+NnLAPz/mGmJSadopo50I7/5bqORv/7ITI5XNNMZ5tJQ75ORZcc04MvSEN1MZMC2XpgB2MvmhUlnnRrw4JqXO0IoY7pUHHjIgKQHN80iyImiI0GKHzoCYj8t20/FouSei/a1VGjvz+sjajJ2QEVtsb3obarDC0W/0L
pane 2250 5040 3050 5570|
spawn 2752 5504 270 1|2688 5504 270 2|2752 5120 90 2|2688 5120 90 1|2496 5376 0 1|2496 5312 0 2|2880 5312 150 1|2880 5440 210 2
mark 2169 4784 Gen 1|-352 3448 Gen 2|526 2340 Gen 3|2368 240 Gen 4|-2626 176 Gen 5|960 -3712 Gen 6|2360 5096 Quick Revive|888 3288 Speed Cola|2328 -232 Jug|-2355 -36 Stamin-Up|0 -480 Mule Kick|0 0 Pack-a-Punch|2439 5356 M14|1538 3697 870|708 2629 AK74u|2039 4520 Ballista|2239 3536 B23R|-62 -2746 B23R|1271 -2593 Five-seven|-928 3036 Five-seven|3237 -429 MP40|-517 4504 MP40|-640 693 MP40|572 -2519 STG-44|803 -2886 Semtex|2301 2860 Semtex|146 -2987 workbench|2312 723 workbench|-888 2331 workbench|2968 5368 Wunderfizz|772 2544 Wunderfizz|-268 3712 Wunderfizz
deck Nuke|Insta-Kill|Max Ammo|Double Points|?Fire Sale|-free perk|-bonus points|-team points|Zombie Blood
item box|Box|qmr|360 2544:Gen 3|2900 5520:Gen 1|-528 3832:Gen 2|2056 456:Gen 4|-2856 176:Gen 5|1120 -2720:Church (Gen 6)
start box 0 2
item drop|First drop|qm
item top|Shield top|qmr|3184 4191:fire tunnel:fire tunnel?|1692 3970:870 MCS:by the 870 MCS|431 2654:Gen 3 box:by the Gen 3 box
item bracket|Shield bracket|qmr|945 4263:N trench:trench north of Speed Cola?|-1685 3899:far W trench:trench far west of Gen 2?|-291 4312:Gen 2 MP40:by the Gen 2 MP40
item sdoor|Shield door|mr|3282 -144:MP40 past Gen 4:by the MP40 past Gen 4|1257 -75:field, Gen 4 side:field between Gen 4 and the dig site?|-1216 -190:field, Gen 5 side:field between Gen 5 and the dig site?
item wunder|Wunderfizz|mr|2660 76:Gen 4|-2360 176:Gen 5
item body|Drone body|mr|1336 -1867:ice tunnel:ice tunnel entrance?|-999 -1408:field, W of church:field west of the church path?|1695 -1281:field, E of church:field east of the church path?
item engine|Drone engine|m|-112 375:dig site, top:top of the dig site|-283 -190:dig site, ledge:dig site, upper ledge?|142 -97:dig site, bottom:bottom, by the staff stands
item ice|Ice record|m|-37 4354:E of the MP40:trench east of the Gen 2 MP40?|-510 3962:Gen 2 box:by the Gen 2 box|28 3855:E of Wunderfizz:just east of the Gen 2 Wunderfizz?
item wind|Wind record|m|-2363 59:under Stamin-Up:below Stamin-Up?|-2674 758:lightning tunnel:lightning tunnel entrance?|-2454 -75:Stamin-Up:by Stamin-Up
item bolt|Lightning record|m|2544 38:Gen 4 Wunderfizz:by the Gen 4 Wunderfizz|3503 1240:wind tunnel:wind tunnel?|1477 236:W of Gen 4 box:field west of the Gen 4 box?
item fire|Fire record|m|776 -2423:church, upstairs:upstairs, by the STG-44|1167 -3555:Gen 6:by Gen 6|563 -2521:church, below:downstairs, below the STG-44
item master|Master record|m|154 161:Pack-a-Punch:top, by Pack-a-Punch|-139 894:N of the dig site:field north of the dig site?|-302 -944:S of the dig site:field south of the dig site?
item player|Record player|m|-343 -6:dig site, W ledge:dig site, west ledge?|-272 262:dig site, NW ledge:dig site, northwest ledge?
item shovelc|Church shovel|m|300 -2532:N of the workbench:north of the church workbench?|139 -2910:church workbench:by the church workbench
item shovelf|Field shovel|m|-2369 156:below Gen 5:below the Gen 5 Wunderfizz?|2447 707:Gen 4 workbench:by the Gen 4 workbench
item torch1|Fire torch 1|ms|585 -2319:1500 door:by the 1500 door|291 -2397:W of the 1500 door:west of the 1500 door?
item torch3|Fire torch 3|ms|736 -2883:Semtex:by the Semtex|149 -3042:workbench:by the church workbench
item torch4|Fire torch 4|ms|-68 -2639:B23R:by the B23R|1105 -2640:Five-seven:by the Five-seven
item snow|First snow|mu|round 4|round 3
item r5|Round 5|us|5|-
item r6|Round 6|us|6|-
item r7|Round 7|us|7|-
item r8|Round 8|us|8|-
item r9|Round 9|us|9|-
item ring1|Smallest ring|s|3 hits|2 hits|1 hit
item ring2|Second ring|s|3 hits|2 hits|1 hit
item ring3|Third ring|s|3 hits|2 hits|1 hit
item ring4|Largest ring|s|3 hits|2 hits|1 hit
row Box starts at|box
row Then moves to|>box
row First drops|>drop
gap
row Shield top|top
row Shield bracket|bracket
row Shield door|sdoor
gap
row Wunderfizz|wunder
row Drone body|body
row Drone engine|engine
gap
row Record player|player
row Master record|master
row Ice record|ice
row Wind record|wind
row Lightning rec.|bolt
row Fire record|fire
gap
row Church shovel|shovelc
row Field shovel|shovelf
row Fire torch 1|torch1
row Fire torch 3|torch3
row Fire torch 4|torch4
gap
row First snow|snow
row Rain in rounds|r5,r6,r7,r8,r9
row Wind rings|ring1,ring2,ring3,ring4
roll spawn 76; to 2; box; deck; to 57; pick shovelc; skip 1; pick shovelf; pick ring2; pick ring3; pick ring4; pick ring1; pick torch1; pick torch3; pick torch4; skip 1; pick ice; pick wind; pick bolt; pick fire; pick master; pick player
roll to 92; pick wunder; to 102; pick body; pick engine; pick top; pick sdoor; pick bracket
roll to 117; half snow; half r5; half r6; half r7; half r8; half r9

";
}
