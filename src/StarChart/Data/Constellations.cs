namespace StarChart.Data;

/// <summary>
/// Full IAU constellation names for the three-letter abbreviations used in the star catalogue.
/// </summary>
public static class Constellations
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["And"] = "Andromeda",
        ["Ant"] = "Antlia",
        ["Aps"] = "Apus",
        ["Aqr"] = "Aquarius",
        ["Aql"] = "Aquila",
        ["Ara"] = "Ara",
        ["Ari"] = "Aries",
        ["Aur"] = "Auriga",
        ["Boo"] = "Boötes",
        ["Cae"] = "Caelum",
        ["Cam"] = "Camelopardalis",
        ["Cnc"] = "Cancer",
        ["CVn"] = "Canes Venatici",
        ["CMa"] = "Canis Major",
        ["CMi"] = "Canis Minor",
        ["Cap"] = "Capricornus",
        ["Car"] = "Carina",
        ["Cas"] = "Cassiopeia",
        ["Cen"] = "Centaurus",
        ["Cep"] = "Cepheus",
        ["Cet"] = "Cetus",
        ["Cha"] = "Chamaeleon",
        ["Cir"] = "Circinus",
        ["Col"] = "Columba",
        ["Com"] = "Coma Berenices",
        ["CrA"] = "Corona Australis",
        ["CrB"] = "Corona Borealis",
        ["Crv"] = "Corvus",
        ["Crt"] = "Crater",
        ["Cru"] = "Crux",
        ["Cyg"] = "Cygnus",
        ["Del"] = "Delphinus",
        ["Dor"] = "Dorado",
        ["Dra"] = "Draco",
        ["Equ"] = "Equuleus",
        ["Eri"] = "Eridanus",
        ["For"] = "Fornax",
        ["Gem"] = "Gemini",
        ["Gru"] = "Grus",
        ["Her"] = "Hercules",
        ["Hor"] = "Horologium",
        ["Hya"] = "Hydra",
        ["Hyi"] = "Hydrus",
        ["Ind"] = "Indus",
        ["Lac"] = "Lacerta",
        ["Leo"] = "Leo",
        ["LMi"] = "Leo Minor",
        ["Lep"] = "Lepus",
        ["Lib"] = "Libra",
        ["Lup"] = "Lupus",
        ["Lyn"] = "Lynx",
        ["Lyr"] = "Lyra",
        ["Men"] = "Mensa",
        ["Mic"] = "Microscopium",
        ["Mon"] = "Monoceros",
        ["Mus"] = "Musca",
        ["Nor"] = "Norma",
        ["Oct"] = "Octans",
        ["Oph"] = "Ophiuchus",
        ["Ori"] = "Orion",
        ["Pav"] = "Pavo",
        ["Peg"] = "Pegasus",
        ["Per"] = "Perseus",
        ["Phe"] = "Phoenix",
        ["Pic"] = "Pictor",
        ["Psc"] = "Pisces",
        ["PsA"] = "Piscis Austrinus",
        ["Pup"] = "Puppis",
        ["Pyx"] = "Pyxis",
        ["Ret"] = "Reticulum",
        ["Sge"] = "Sagitta",
        ["Sgr"] = "Sagittarius",
        ["Sco"] = "Scorpius",
        ["Scl"] = "Sculptor",
        ["Sct"] = "Scutum",
        ["Ser"] = "Serpens",
        ["Sex"] = "Sextans",
        ["Tau"] = "Taurus",
        ["Tel"] = "Telescopium",
        ["Tri"] = "Triangulum",
        ["TrA"] = "Triangulum Australe",
        ["Tuc"] = "Tucana",
        ["UMa"] = "Ursa Major",
        ["UMi"] = "Ursa Minor",
        ["Vel"] = "Vela",
        ["Vir"] = "Virgo",
        ["Vol"] = "Volans",
        ["Vul"] = "Vulpecula",
    };

    /// <summary>Returns the full constellation name, or <c>null</c> when the abbreviation is unknown.</summary>
    public static string? FullName(string? abbreviation)
    {
        if (string.IsNullOrWhiteSpace(abbreviation))
        {
            return null;
        }

        return Names.TryGetValue(abbreviation.Trim(), out var name) ? name : null;
    }

    /// <summary>Number of constellations in the map.</summary>
    public static int Count => Names.Count;
}
