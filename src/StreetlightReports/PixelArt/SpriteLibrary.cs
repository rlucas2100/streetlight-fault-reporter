namespace StreetlightReports.PixelArt;

/// <summary>
/// The pixel art used across the site, drawn as text: one character is one pixel and
/// '.' is transparent. <see cref="Palette"/> maps each character to a colour.
/// Edit a picture by editing its rows; every row in a layer must be the same length.
/// </summary>
public static class SpriteLibrary
{
    /// <summary>Character to colour. The name becomes a CSS class (px-name) so styles can recolour or animate it.</summary>
    public static readonly IReadOnlyDictionary<char, Ink> Palette = new Dictionary<char, Ink>
    {
        ['N'] = new("night-1", "#0b1d3a"),
        ['n'] = new("night-2", "#13284d"),
        ['j'] = new("night-3", "#1f2f5c"),
        ['s'] = new("star", "#8fa3d9"),
        ['S'] = new("star-bright", "#f1f5ff"),
        ['M'] = new("moon", "#f4efd3"),
        ['m'] = new("moon-shade", "#cfc69b"),
        ['D'] = new("day-1", "#7cc4f5"),
        ['d'] = new("day-2", "#b5e0fb"),
        ['U'] = new("sun", "#ffd94a"),
        ['u'] = new("sun-rim", "#ffb31a"),
        ['w'] = new("cloud", "#ffffff"),
        ['v'] = new("cloud-shade", "#d7ebfa"),
        ['P'] = new("post", "#3a4559"),
        ['p'] = new("post-light", "#5a6a85"),
        ['q'] = new("post-dark", "#232b3a"),
        ['H'] = new("head", "#2a3242"),
        ['h'] = new("head-light", "#4b5870"),
        ['G'] = new("glass-on", "#fff6cf"),
        ['Y'] = new("glass-edge", "#ffc247"),
        ['O'] = new("glass-off", "#55607a"),
        ['o'] = new("glass-off-light", "#76829c"),
        ['L'] = new("plate", "#e9edf5"),
        ['l'] = new("plate-text", "#3a4559"),
        ['J'] = new("plate-dim", "#6b7690"),
        ['g'] = new("glow-strong", "#ffd27a", 0.5),
        ['f'] = new("glow-soft", "#ffc65c", 0.24),
        ['e'] = new("glow-faint", "#ffbd45", 0.11),
        ['y'] = new("ray", "#ffb31a"),
        ['K'] = new("kerb", "#7d8597"),
        ['T'] = new("pavement", "#3b4254"),
        ['t'] = new("pavement-line", "#323848"),
        ['A'] = new("road", "#262b37"),
        ['a'] = new("road-line", "#c9ccd4"),
        ['B'] = new("brick", "#4a3436"),
        ['b'] = new("brick-dark", "#36272a"),
        ['R'] = new("roof", "#28324a"),
        ['r'] = new("roof-light", "#36425e"),
        ['W'] = new("window-lit", "#ffd27a"),
        ['X'] = new("window-dark", "#1a2236"),
        ['F'] = new("stone", "#8b8f9c"),
        ['Q'] = new("door", "#2d4a3e"),
        ['z'] = new("wall", "#5a4446"),
        ['C'] = new("chimney-pot", "#9a5b3c"),
        ['1'] = new("coat", "#b8434a"),
        ['2'] = new("skin", "#c98d6b"),
        ['3'] = new("trousers", "#2b3346"),
        ['4'] = new("phone", "#bfe6ff"),
        ['8'] = new("hair", "#2a1c17"),
        ['Z'] = new("signal-housing", "#1f2533"),
        ['5'] = new("signal-red", "#e5484d"),
        ['6'] = new("signal-amber", "#ffb224"),
        ['7'] = new("signal-green", "#30a46c"),
        ['V'] = new("pin-outline", "#0b0c10"),
        ['I'] = new("pin-fill", "#0b1d3a"),
        ['c'] = new("pin-shine", "#ffffff", 0.35),
        ['x'] = new("pin-dot", "#ffb224"),
        ['0'] = new("pin-glyph", "#ffffff"),
    };

    public static readonly PixelSprite LampOut = new("lamp-out", Palette, background: 'N',
    [
        new("base", """
            NNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNNNNNNNNNNNNNNNsNNNNNNNNNN
            NNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNN
            NNNsNNNNNNNNNNNNNNNNNNNNNMMMNNNN
            NNNNNNNNNNNNNNNNNNNNNNNNMMMMmNNN
            NNNNNNNNpppppppphhhhhhhNMMMmmNNN
            NNNNNNNpPPPPPPPPHHHHHHHHMMMMmNNN
            NNNNNNNpPqNNNNNNNOooOOONNMMmNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNspPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            nNnNnNnpPqnNnNnNnNnNnNnNnNnsnNnN
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnsnnnnJJJnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnJlJnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnJJJnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            njnjnjppPqqjnjnjnjnjnjnjnjnjnjnj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            KKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKK
            TTTTTtTTTTTTTtTTTTTTTtTTTTTTTtTT
            TTtTTTTTTTtTTTTTTTtTTTTTTTtTTTTT
            TTTTTTTtTTTTTTTtTTTTTTTtTTTTTTTt
            TTTTtTTTTTTTtTTTTTTTtTTTTTTTtTTT
            """),
    ]);

    public static readonly PixelSprite LampFlicker = new("lamp-flicker", Palette, background: 'N',
    [
        new("base", """
            NNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNNNNNNNNNNNNNNNsNNNNNNNNNN
            NNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNN
            NNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNNpppppppphhhhhhhNNNNNNNNN
            NNNNNNNpPPPPPPyPHHHHHHHHNyNNNNNN
            NNNNNNNpPqNNNyNNNYGGGGYNNNyNNNNN
            NNNNNNNpPqNNNNyNNNNNNNNNNyNNNNNN
            NNNNNNspPqNNNyNNNNNNNNNNNNyNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNpPqNNNNNNNNNNNNNNNNNNNNNN
            nNnNnNnpPqnNnNnNnNnNnNnNnNnsnNnN
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnsnnnnLLLnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnLlLnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnLLLnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            nnnnnnnpPqnnnnnnnnnnnnnnnnnnnnnn
            njnjnjppPqqjnjnjnjnjnjnjnjnjnjnj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            jjjjjjppPqqjjjjjjjjjjjjjjjjjjjjj
            KKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKK
            TTTTTtTTTTTTTtTTTTTTTtTTTTTTTtTT
            TTtTTTTTTTtTTTTTTTtTTTTTTTtTTTTT
            TTTTTTTtTTTTTTTtTTTTTTTtTTTTTTTt
            TTTTtTTTTTTTtTTTTTTTtTTTTTTTtTTT
            """),
        new("glow", """
            ................................
            ................................
            ................................
            ................................
            ................................
            ................................
            ................eeeeeee.........
            ..............ef.......fe.......
            ...............ffgggggff........
            ................eefffee.........
            ...............eeefffeee........
            ................eefffee.........
            ...............eeefffeee........
            ..............eeeeeeeeeee.......
            ...............eeeeeeeee........
            ..............eeeeeeeeeee.......
            .............eeeeeeeeeeeee......
            ..............eeeeeeeeeee.......
            .............eeeeeeeeeeeee......
            ............eeeeeeeeeeeeeee.....
            .............eeeeeeeeeeeee......
            ............eeeeeeeeeeeeeee.....
            ...........eeeeeeeeeeeeeeeee....
            ............eeeeeeeeeeeeeee.....
            ...........eeeeeeeeeeeeeeeee....
            ............eeeeeeeeeeeeeee.....
            ...........eeeeeeeeeeeeeeeee....
            .........ffffffgggggggggffffff..
            .........eeeeeefffffffffeeeeee..
            ................................
            ................................
            ................................
            """),
    ]);

    public static readonly PixelSprite LampDay = new("lamp-day", Palette, background: 'D',
    [
        new("base", """
            DDuuDDDDDDDDDDDDDDDDDDDDDDDDDDDD
            DUUUUDDDDDDDDDDDDDDDDDDDDDDDDDDD
            uUUUUuDDDDDDDDDDDDDDDDDDDDDDDDDD
            uUUUUuDDDDDDDDDDDDDDDDDDDDDDDDDD
            DUUUUDDDDDDDDDDDDDDDDDDDDDDDDDDD
            DDuuDDDDpppppppphhhhhhhDDDDDDDDD
            DDDDDDDpPPPPPPPPHHHHHHHHDDDDDDDD
            DDDDDDDpPqDDDyyDDYGGGGYDDyyDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDpPqDDDDDDyDDyDDDyDDDDDDDD
            DDDDDDDpPqDDDDDyDDDyDDDDyDDDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDwwwDDDDDD
            DDDDDDDpPqDDDDDDDDDDDwwwwwwwDDDD
            DDDDDDDpPqDDDDDDDDDDwwwwwwwwwwDD
            DDDDDDDpPqDDDDDDDDDDvvvvvvvvvvDD
            DDDDDDDLLLDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDLlLDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDLLLDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDDDDDDDDDD
            DDDDDDDpPqDDDDDDDDDDDDDDDDDDDDDD
            dDdDdDdpPqdDdDdDdDdDdDdDdDdDdDdD
            ddddddppPqqddddddddddddddddddddd
            ddddddppPqqddddddddddddddddddddd
            ddddddppPqqddddddddddddddddddddd
            ddddddppPqqddddddddddddddddddddd
            KKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKK
            TTTTTtTTTTTTTtTTTTTTTtTTTTTTTtTT
            TTtTTTTTTTtTTTTTTTtTTTTTTTtTTTTT
            TTTTTTTtTTTTTTTtTTTTTTTtTTTTTTTt
            TTTTtTTTTTTTtTTTTTTTtTTTTTTTtTTT
            """),
    ]);

    public static readonly PixelSprite Logo = new("logo", Palette, background: null,
    [
        new("base", """
            ................
            ................
            .....pppphhhhh..
            ....pPPPPHHHHH..
            ....pP....YGGY..
            ....pP..........
            ....pP...y.yy.y.
            ....pP..y......y
            ....pP..........
            ....pP..........
            ....pP..........
            ....pP..........
            ....pP..........
            ...ppPP.........
            ..pppPPP........
            ................
            """),
    ]);

    public static readonly PixelSprite Signal = new("signal", Palette, background: null,
    [
        new("base", """
            .ZZZ.
            Z555Z
            Z555Z
            Z555Z
            ZZZZZ
            Z666Z
            Z666Z
            Z666Z
            ZZZZZ
            Z777Z
            Z777Z
            Z777Z
            .ZZZ.
            """),
    ]);

    public static readonly PixelSprite Hero = new("hero", Palette, background: 'N',
    [
        new("base", """
            NNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNNNNNNNNNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNN
            NNNNsNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNNMMMNNNNNNNNNNsNNN
            NNNNNNNNNNNNNNNNNNNsSsNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNMMMMmNNNNNNNNsSsNN
            NNNNNNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNMMMmmNNNNNNNNNsNNN
            NNNNNNNNNNNNNNNsNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNNMMMMmNNNNNNNNNNNNN
            NNNNNNNNNNNpppppppphhhhhhhNNNNNNNNNNNNNNNNNpppppppphhhhhhhNNNNNsNNNNNNNNNNNpppppppphhhhhhhNNNNNN
            NNNNNNNNNNpPPPPPPPPHHHHHHHHNNNNNNNNNNNNNNNpPPPPPPPPHHHHHHHHNNNNNNNNNNNNNNNpPPPPPPPPHHHHHHHHNNNNN
            NNNNNNNNNNpPqNNNNNNNYGGGGYNNNNNNNsNNNNNNNNpPqsNNNNNNOooOOONNNNNNNNNNNNNNNNpPqNNNNNNNYGGGGYNNNNNN
            nNnNnNnNnspPqNnCnCnNnNnNnNnNnNnNnNnNnCnCnNpPqNnNnNnNnNnNnsnCnCnNnNnNnNnNnNpPqNnNnCnCnNnNnNnNnNnN
            nnnnnnnnnnpPqnnBBBBnnnnnnnnnnnnnnnnnnBBBBnpPqnnnnnnnnnnnnnnBBBBnnnnnnnnnnnpPqnnnnBBBBnnnnnnnnnnn
            nnnnnnnnnnpPqnnbbbbnnnnnnnnnnnnnnnnnnbbbbnpPqnnnnnnnnnnnnnnbbbbnnnnnnnnnnnpPqnnnnbbbbnnnnnnnnnnn
            nnnnnnnnnnpPqnnbbbbnnnnnnnnnnnnnnnnnnbbbbnpPqnnnnnnnnnnnnnnbbbbnnnnnnnnnnnpPqnnnnbbbbnnnnnnnnnnn
            nnnnnnnnnnpPqnnbbbbnnnnnnnnnnnnnnnnnnbbbbnpPqnnnnnnnnnnnnnnbbbbnnnnnnnnnnnpPqnnnnbbbbnnnnnnnnnnn
            rrrrrrrrrrpPqrrrrrrrrrrrrrrrrrrrrrrrrrrrrrpPqrrrrrrrrrrrrrrrrrrrrrrrrrrrrrpPqrrrrrrrrrrrrrrrrrrr
            RRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRRRRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRRRRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRR
            RRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRRRRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRRRRRRRRRRRRpPqRRRRRRRRRRRRRRRRRRR
            BBBBBBBBBBpPqBBBbBBBBBBBBBBBBBBBBBBBBBbBBBpPqBBBBBBBBBBBBBBBbBBBBBBBBBBBBBpPqBBBBBbBBBBBBBBBBBBB
            BbBBBBBbBBpPqbBBbbBBBBBbBBBBBbBBBBBbBBbbBBpPqbBBBBBbBBBBBbBBbbBBBBBbBBBBBbpPqBBbBBbbBBBBBbBBBBBb
            FFFBBBFFFFpPqBBBbBBFFFFFFBBBFFFFFFBBBBbBBFpPqFFBBBFFFFFFBBBBbBBFFFFFFBBBFFpPqFBBBBbBBFFFFFFBBBFF
            WWbBBBBXXXpPqBbBbBbBXXXXbBBBBWWWWBBBbBbBbBpPqWbBBBBWWWWBBBbBbBbBXXXXbBBBBXpPqBBBbBbBbBWWWWbBBBBX
            WWBBBBBXXXpPqBBBbBBBXXXXBBBBBWWWWBBBBBbBBBpPqWBBBBBWWWWBBBBBbBBBXXXXBBBBBXpPqBBBBBbBBBWWWWBBBBBX
            FFBbBBBFFFpPqBBbbBBbFFFFBbBBBFFFFBBBBbbBBbpPqFBbBBBFFFFBBBBbbBBbFFFFBbBBBFpPqBBBBbbBBbFFFFBbBBBF
            WWBBBBBXXXpPqBBBbBBBXXXXBBBBBWWWWBBBBBbBBBpPqWBBBBBWWWWBBBBBbBBBXXXXBBBBBXpPqBBBBBbBBBWWWWBBBBBX
            WWBBBBbXXXpPqBBBbBBBXXXXBBBBbWWWWBbBBBbBBBpPqWBBBBbWWWWBbBBBbBBBXXXXBBBBbXpPqBbBBBbBBBWWWWBBBBbX
            FFFBBBFFFFpPqBBBbBBFFFFFFBBBFFFFFFBBBBbBBFpPqFFBBBFFFFFF88BBbBBFFFFFFBBBFFpPqFBBBBbBBFFFFFFBBBFF
            BbBBBBBbBFLLLFBBbbBBBBBbBBBBBbBFFFFFBBbbBBJJJbBBBBBbBFF8222BbbBBBBBbBBBBBbLLLFFFBBbbBBBBBbBBBBBb
            FFFFFFBBBBLlLBBBbBFFFFFFFFFFBBBBXXXBBBbBFFJlJFFFFFBBBBWW222BbBFFFFFFFFFFBBLlLWWBBBbBFFFFFFFFFFBB
            FWWWWBBBbBLLLBbBbBbXXXFXXXXBBBbBQQQBbBbBbWJJJWWWWBBBbBQQ11b4bBbWWWFWWWWBBBLLLQQBbBbBbXXXFXXXXBBB
            FWWWWBBBBBpPqBBBbBBXXXFXXXXBBBBBQQQBBBbBBWpPqWWWWBBBBBQ1111BbBBWWWFWWWWBBBpPqQQBBBbBBXXXFXXXXBBB
            FWWWWBBBBbpPqBBbbBBXXXFXXXXBBBBbQQQBBbbBBWpPqWWWWBBBBbQ1111bbBBWWWFWWWWBBBpPqQQBBbbBBXXXFXXXXBBB
            zzzzzzzBBBpPqzzzzzBXXzzzzzzzzBBBzzzzzzzzBWpPqzzzzzzBBBzz11zzzzBWWzzzzzzzzBpPqzzzzzzzBXXzzzzzzzzB
            tTTTTTTTTppPqqTTTTTTtTTTTTTTTTtTTTTTTTTTtppPqqTTTTtTTTTT33TTtTTTTTTTTTtTTppPqqTTtTTTTTTTTTtTTTTT
            TTTTTTtTTppPqqTTtTTTTTTTTTtTTTTTTTTTtTTTTppPqqtTTTTTTTTT33TTTTTTTTtTTTTTTppPqqTTTTTTTTtTTTTTTTTT
            TTtTTTTTTppPqqTTTTTTTTtTTTTTTTTTtTTTTTTTTppPqqTTTTTTtTTT3T3TTTtTTTTTTTTTtppPqqTTTTtTTTTTTTTTtTTT
            TTTTTTTTtppPqqTTTTtTTTTTTTTTtTTTTTTTTTtTTppPqqTTtTTTTTTT3T3TTTTTTTTTtTTTTppPqqtTTTTTTTTTtTTTTTTT
            KKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKK
            AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA
            aaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAAaaaaaaAAAAAA
            AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA
            """),
        new("glow", """
            ................................................................................................
            ................................................................................................
            ................................................................................................
            ................................................................................................
            ................................................................................................
            ................................................................................................
            ................................................................................................
            ...................eeeeeee.........................................................eeeeeee......
            .................ef.......fe.....................................................ef.......fe....
            ..................ffgggggff.......................................................ffgggggff.....
            ..................eeefffeee.......................................................eeefffeee.....
            ...................eefffee.........................................................eefffee......
            ..................eeefffeee.......................................................eeefffeee.....
            .................eeeefffeeee.....................................................eeeefffeeee....
            ..................eeeeeeeee.......................................................eeeeeeeee.....
            .................eeeeeeeeeee.....................................................eeeeeeeeeee....
            ..................eeeeeeeee.......................................................eeeeeeeee.....
            .................eeeeeeeeeee.....................................................eeeeeeeeeee....
            ................eeeeeeeeeeeee...................................................eeeeeeeeeeeee...
            .................eeeeeeeeeee.....................................................eeeeeeeeeee....
            ................eeeeeeeeeeeee...................................................eeeeeeeeeeeee...
            ...............eeeeeeeeeeeeeee.................................................eeeeeeeeeeeeeee..
            ................eeeeeeeeeeeee...................................................eeeeeeeeeeeee...
            ...............eeeeeeeeeeeeeee.................................................eeeeeeeeeeeeeee..
            ..............eeeeeeeeeeeeeeeee...............................................eeeeeeeeeeeeeeeee.
            ...............eeeeeeeeeeeeeee.................................................eeeeeeeeeeeeeee..
            ..............eeeeeeeeeeeeeeeee............................e..................eeeeeeeeeeeeeeeee.
            .............eeeeeeeeeeeeeeeeeee...........................fe................eeeeeeeeeeeeeeeeeee
            ..............eeeeeeeeeeeeeeeee...............................................eeeeeeeeeeeeeeeee.
            .............eeeeeeeeeeeeeeeeeee.............................................eeeeeeeeeeeeeeeeeee
            ............eeeeeeeeeeeeeeeeeeeee...........................................eeeeeeeeeeeeeeeeeeee
            .............eeeeeeeeeeeeeeeeeee.............................................eeeeeeeeeeeeeeeeeee
            ............eeeeeeeeeeeeeeeeeeeee...........................................eeeeeeeeeeeeeeeeeeee
            ...........eeeeeeeeeeeeeeeeeeeeeee.........................................eeeeeeeeeeeeeeeeeeeee
            ............eeeeeeeeeeeeeeeeeeeee...........................................eeeeeeeeeeeeeeeeeeee
            ...........eeeeeeeeeeeeeeeeeeeeeee.........................................eeeeeeeeeeeeeeeeeeeee
            ..........ffffffgggggggggggggffffff.......................................ffffffgggggggggggggfff
            ..........eeeeeeefffffffffffeeeeeee.......................................eeeeeeefffffffffffeeee
            ................................................................................................
            ................................................................................................
            """),
    ]);

    /// <summary>
    /// The map pin (iteration 2). CSS shows one glyph layer and sets the fill colour per status:
    /// a dot for a new report, "!" for received, "..." for in progress and a tick for resolved,
    /// so pins differ in shape as well as colour.
    /// </summary>
    public static readonly PixelSprite Pin = new("pin", Palette, background: null,
    [
        new("base", """
            ....VVVVV....
            ..VVIIIIIVV..
            .VIcIIIIIIIV.
            .VcIIIIIIIIV.
            VIIIIIIIIIIIV
            VIIIIIIIIIIIV
            VIIIIIIIIIIIV
            .VIIIIIIIIIV.
            .VIIIIIIIIIV.
            ..VIIIIIIIV..
            ...VIIIIIV...
            ....VIIIV....
            .....VIV.....
            ......V......
            """),
        new("dot", """
            .............
            .............
            .............
            .....xxx.....
            ....xxxxx....
            ....xxxxx....
            ....xxxxx....
            .....xxx.....
            .............
            .............
            .............
            .............
            .............
            .............
            """),
        new("alert", """
            .............
            .............
            .............
            ......0......
            ......0......
            ......0......
            .............
            ......0......
            .............
            .............
            .............
            .............
            .............
            .............
            """),
        new("progress", """
            .............
            .............
            .............
            .............
            .............
            ....0.0.0....
            .............
            .............
            .............
            .............
            .............
            .............
            .............
            .............
            """),
        new("tick", """
            .............
            .............
            .............
            ........0....
            .......0.....
            ....0.0......
            .....0.......
            .............
            .............
            .............
            .............
            .............
            .............
            .............
            """),
    ]);

    /// <summary>Every sprite, looked up by the name used in the &lt;pixel-sprite&gt; tag.</summary>
    public static readonly IReadOnlyDictionary<string, PixelSprite> All =
        new[] { LampOut, LampFlicker, LampDay, Logo, Signal, Hero, Pin }.ToDictionary(sprite => sprite.Name);
}
