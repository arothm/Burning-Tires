using BurningTires.World;
using UnityEngine;

namespace BurningTires.UI
{
    // The colours of both maps, in the manner of a navigation app: pale land, white streets and
    // yellow motorways by day; slate land and grey streets at night.
    public class MapStyle
    {
        public Color block, yard, park, water, casing, motorway, motorwayCasing, main, street, thin, dirt, track, runway, viaduct, route, routeCasing, label, labelEdge, rim, dot, pinEdge;
        public Color[] land = new Color[12];

        static Color H(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        public static readonly MapStyle Day = Make(false), Dark = Make(true);
        // dark from dusk, light again from dawn
        public static bool Night { get { var d = DayNight.Instance; return d && d.Current.nightK > 0.5f; } }
        public static MapStyle Now => Night ? Dark : Day;

        static MapStyle Make(bool n)
        {
            var s = new MapStyle
            {
                block = H(n ? 0x2B3646u : 0xF3F2EEu), yard = H(n ? 0x273140u : 0xE4E6EAu), park = H(n ? 0x24433Fu : 0xC3E8C8u), water = H(n ? 0x152438u : 0x9CD3F5u),
                casing = H(n ? 0x1B2431u : 0xC9CED6u), motorway = H(n ? 0x8A7650u : 0xFBD874u), motorwayCasing = H(n ? 0x1F2835u : 0xE0A93Au), main = H(n ? 0x5A6A80u : 0xFFFFFFu), street = H(n ? 0x46546Au : 0xFFFFFFu), thin = H(n ? 0x3F4D62u : 0xD3D8DFu),
                dirt = H(n ? 0x5B5143u : 0xE3D5BBu), track = H(n ? 0x9A5148u : 0xF0A59Bu), runway = H(n ? 0x55606Fu : 0xC4CAD3u), viaduct = H(n ? 0x6C78A0u : 0xD9DDF5u),
                route = H(n ? 0x6FA8FFu : 0x1A73E8u), routeCasing = H(n ? 0x1B3E78u : 0x0D47A1u), label = H(n ? 0xD9A679u : 0x5A616Bu), labelEdge = H(n ? 0x1A212Cu : 0xFFFFFFu),
                rim = n ? new Color(1f, 1f, 1f, 0.2f) : new Color(1f, 1f, 1f, 0.9f), dot = n ? new Color(1f, 1f, 1f, 0.5f) : new Color(0.25f, 0.28f, 0.33f, 0.6f), pinEdge = n ? new Color(0.04f, 0.05f, 0.07f, 0.95f) : Color.white,
            };
            for (int i = 0; i < 12; i++) s.land[i] = (Region)i switch
            {
                Region.Sea => s.water, Region.Downtown => H(n ? 0x29333Fu : 0xEBECEFu), Region.OldTown => H(n ? 0x2F3440u : 0xF1ECE4u), Region.Beachfront => H(n ? 0x3A3D3Fu : 0xF8EDC8u), Region.Harbour => H(n ? 0x27323Eu : 0xE5E9EEu),
                Region.Industrial => H(n ? 0x2A323Du : 0xE8E8ECu), Region.Suburbs => H(n ? 0x28383Cu : 0xE6F1E2u), Region.Uptown => H(n ? 0x2A3A40u : 0xEAF2E6u), Region.Canyon => H(n ? 0x38373Bu : 0xF0E4D2u), Region.Highlands => H(n ? 0x203B37u : 0xBFE2C4u),
                Region.Farmland => H(n ? 0x2F3C38u : 0xE3EDCBu), _ => H(n ? 0x2C3540u : 0xE9ECE8u),
            };
            return s;
        }

        public Color Road(RoadKind k) => k switch { RoadKind.Motorway => motorway, RoadKind.Boulevard => main, RoadKind.Avenue => main, RoadKind.Viaduct => viaduct, RoadKind.Dirt => dirt, RoadKind.Track => track, RoadKind.Runway => runway, _ => street };
    }
}
