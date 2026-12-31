// TranZit: every place, name and roll the tool knows. MapDef.cs explains the lines.
// Where the roll positions come from: the order of the random calls in the map's scripts, counted by hand. 11 fast
// restarts of the real game gave everything as predicted. The first load of the map from the menu didn't: it has
// other timing. The second way to join has not been seen in a real load.

public static class TranZitData {
    public const string Data = @"
map tranzit|TranZit|0|Checked in 11 restarts
people Russman|Stuhlinger|Misty|Marlton
join 0 0|24 2
floor -12160|-8576|412|281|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
pane -7230 4880 -6300 5660|
spawn -6785 5591 289 2|-6416 5600 237 2|-6538 5200 164 2|-6915 5155 40 1|-7040 5233 18 1|-6960 5206 44 1|-7144 5264 5 1|-6577 5607 244 2|-6713 5079 120 2|-6929 5444 325 1|-6874 5100 51 1|-6681 5591 266 2
mark -6329 5350 M14|-6925 5554 Olympia|-6710 4993 Quick Revive|-6470 4953 box|-7131 5156 workbench|7958 -6207 box|12083 8160 box|-4838 -7751 box|2192 24 box|1872 -1300 box|1046 -1560 Jug|-5470 -7860 Speed Cola|1810 475 Stamin-Up|8039 -4594 Double Tap|10946 8309 Tombstone|2405 -155 Pack-a-Punch|-7527 4966 870|8171 -6606 870|11180 7636 AK74u|8312 -5420 AK74u|-7692 6003 B23R|1125 872 M14|-11839 -1695 M16|2820 -1305 MP5|611 -993 MP5|-5489 -7983 MP5|7890 -6550 MP5|1084 -1580 Semtex|1940 678 workbench|-4680 -7977 workbench|7460 -458 workbench|11332 8171 workbench|8257 -6525 workbench|12238 8509 power switch
deck Nuke|Insta-Kill|Max Ammo|Double Points|?Carpenter|-insta upgrade|-teller bag
item box|Box|h|-6470 4953:Bus depot|7958 -6207:Farm|12083 8160:Power station|-4838 -7751:Diner garage|2192 24:Town, bar|1872 -1300:Town, south
start box 3
item plow|Bus plow|qmu|-3546 -7214:Diner|-7319 5468:Depot|864 -1533:Town|8639 -5667:Farm
item hatch|Bus hatch|qmu|-3538 -7214:Diner|8619 -5707:Farm|-7340 5430:Depot|921 -1540:Town
item ladder|Bus ladder|qmu|8605 -5699:Farm|-7313 5441:Depot|842 -1548:Town|-3522 -7208:Diner
ask plow 1 at the depot|not there
ask hatch 2 at the depot|not there
ask ladder 1 at the depot|not there
item dolly|Shield dolly|qm|-6119 -7869:middle:diner, middle of the room?|-6467 -7727:far west end:diner, far west end?|-5769 -7873:Speed Cola:diner, by Speed Cola
item sdoor|Shield door|qm|-4486 -7980:workbench:garage, by the workbench|-4995 -7824:box:garage, by the box|-4404 -7740:east end:garage, east end?
item drop|First drop|mf
item hand|Switch hand|mu|12702 7465:far SE corner:power room, far southeast?|11847 7485:SW side:power room, southwest?|12197 7975:box:power room, by the box
item pbody|Switch panel|mu|12081 7650:low floor:power room, the low floor south of the box?|11567 7731:west door:power room, by the west door?|12364 8151:E of the box:power room, just east of the box
item lever|Switch lever|mu|12041 8488:switch, W side:just west of the switch|11881 7304:far S side:power room, far south?|12452 8182:E of the box:upper level, east of the box?
item rpd|Turret RPD|mu|8252 -6496:farmhouse bench:upstairs, above the workbench|7897 -6313:farmhouse box:upstairs, by the box|8352 -4637:barn:barn, by Double Tap?
item mower|Turret mower|mu|8334 -6624:farmhouse porch:by the farmhouse back door?|8107 -4926:barn|8814 -6374:E of the house:outside, east of the house?
item ammo|Turret ammo|mu|8066 -6634:upstairs:upstairs, by the MP5|8029 -6636:downstairs, W:downstairs, west side?|8107 -6694:downstairs, 870:downstairs, by the 870
item pbat|PaP battery|mu|2097 -125:Town bar cellar:Town, under the bar?|1050 997:Town, far N cellar:Town, underground far north?|1804 -88:Town, by PaP:Town, underground west of PaP?|11211 8429:power, W bench:power station, by the trap workbench?|10840 8883:power, NW:power station, northwest?|10735 8382:power, Tombstone:power station, by Tombstone
item papb|PaP body|mu|1053 -134:bank, S side:below the bank, south?|1262 535:bank, N side:below the bank, north?
item papt|PaP table|mu|1152 1185:far N:underground, far north?|1517 -209:to PaP:underground, towards PaP?|1236 310:bank vault:below the bank, middle?
item base|Trap base|mu|11371 8849:NE, bottom:warehouse northeast, bottom?|11432 8902:NE, upper:warehouse northeast, upper?|10930 8176:Tombstone:by Tombstone
item tube|Trap TV tube|mu|10677 8162:W of Tombstone:just west of Tombstone?|11452 8758:NE side:warehouse, northeast?|10574 8846:NW corner:warehouse, northwest corner?
item tbat|Trap battery|mu|2097 -125:Town bar cellar:Town, under the bar?|1050 997:Town, far N cellar:Town, underground far north?|1804 -88:Town, by PaP:Town, underground west of PaP?|11211 8429:power, W bench:power station, by the trap workbench?|10840 8883:power, NW:power station, northwest?|10735 8382:power, Tombstone:power station, by Tombstone
item wires|Jet Gun wires|mu|11028 8913:N side:warehouse bottom, north?|11760 8643:NE side:warehouse bottom, by the power door?|10976 8392:below Tombstone:below Tombstone?
item engine|Jet Gun engine|mu|-11451 -1381:tunnel, M16:tunnel, near the M16?|-10647 -506:tunnel, E end:tunnel, east end?|-11827 -1204:tunnel, W wall:tunnel, north of the M16?
item gauges|Jet Gun gauges|mu|5399 6900:cabin, E:cabin on the power-to-town road, east?|5101 6909:cabin, middle:cabin on the power-to-town road, middle?|5031 6844:cabin, W:cabin on the power-to-town road, west?
item handles|Jet Gun handles|mu|13979 -403:cornfield, N:cornfield building, north?|13863 -873:cornfield, middle:cornfield building, middle?|13933 -1371:cornfield, S:cornfield building, south?
item sqbox|Nav table box|ms|8350 -6818:Farm:farmhouse, by the back door?|2015 -1345:Town, S box:Town, by the south box
item scaf|Nav scaffolding|ms|11360 8490:power, bottom:power station warehouse, bottom?|-11814 -1040:tunnel:tunnel, near the M16?
item radio|Nav radio|ms|13830 -1274:cornfield:cornfield building|-4184 -7673:Diner, E road:east of the diner garage?
item w1|Depot|sn40
item w2|Diner|sn40
item w3|Farm|sn40
item w4|Power|sn40
item w5|Town|sn40
row Box moves to|>box
row First drops|>drop
gap
row Bus plow|plow
row Bus hatch|hatch
row Bus ladder|ladder
gap
row Shield dolly|dolly
row Shield door|sdoor
gap
row Switch hand|hand
row Switch panel|pbody
row Switch lever|lever
gap
row PaP battery|pbat
row PaP body|papb
row PaP table|papt
gap
row Turret RPD|rpd
row Turret mower|mower
row Turret ammo|ammo
gap
row Trap base|base
row Trap TV tube|tube
row Trap battery|tbat
gap
row Jet Gun wires|wires
row Jet Gun engine|engine
row Jet Gun gauges|gauges
row Jet Gun handles|handles
gap
row Nav table box|sqbox
row Nav scaffolding|scaf
row Nav radio|radio
row Bus stop times|w1,w2,w3,w4,w5
roll spawn 46; to 2; box; skip 5; deck; to 87; idle 12; sounds 65; skip 2; pick sqbox; pick scaf; pick radio; pick dolly; pick sdoor; skip 2; num w1 140; num w2 140; num w3 140; num w4 140; num w5 140
roll sounds 66; pick hand; pick pbody; pick lever; sounds 68; claim pbat 1 000111; pick papb; pick papt; sounds 72; pick rpd; pick mower; pick ammo; sounds 74; pick base; pick tube; claim tbat 1 000111; sounds 76; pick wires; pick engine; pick gauges; pick handles
roll sounds 78; claim plow 2 0123; sounds 80; claim hatch 2 0312; sounds 84; claim ladder 2 3120
";
}
