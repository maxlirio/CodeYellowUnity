using UnityEngine;

// Deck palettes — port of SHIP_THEMES in ship.js. Deck flavor climbs toward
// the reactor: cargo first, then habitation, engineering, the command spire.
public class DeckTheme
{
    public string id, name;
    public Color fog, hemi, amb, accent;
    public float density;

    static Color Hex(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }

    public static readonly DeckTheme[] ALL = {
        new DeckTheme { id = "cargo", name = "The Cargo Decks", fog = Hex(0x0a0d12), density = 0.0066f,
            hemi = Hex(0xfff0dd), amb = Hex(0xbcae92), accent = Hex(0xffa028) },
        new DeckTheme { id = "hab", name = "The Habitation Ring", fog = Hex(0x0a1214), density = 0.0060f,
            hemi = Hex(0xe6fbfc), amb = Hex(0x9fc4c9), accent = Hex(0x2fd6c8) },
        new DeckTheme { id = "engineering", name = "The Engineering Decks", fog = Hex(0x120a08), density = 0.0077f,
            hemi = Hex(0xffd8c4), amb = Hex(0xc09488), accent = Hex(0xff4a1f) },
        new DeckTheme { id = "command", name = "The Command Spire", fog = Hex(0x0e0a16), density = 0.0060f,
            hemi = Hex(0xeae2ff), amb = Hex(0xa79cd4), accent = Hex(0x8a5cff) },
    };

    public static DeckTheme For(int floor)
    {
        int k = (((floor - 1) % 9) + 9) % 9; // 0..8 within each 9-deck run
        string id = k < 3 ? "cargo" : k < 5 ? "hab" : k < 7 ? "engineering" : "command";
        foreach (var t in ALL) if (t.id == id) return t;
        return ALL[0];
    }
}
