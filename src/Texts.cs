namespace DealerSubmenu
{
    /// <summary>The menu's own words in the game's eight languages. "Back" is the game's own translation.</summary>
    internal readonly struct Texts
    {
        /// <summary>{0} = number of cars.</summary>
        internal readonly string Modded;

        /// <summary>{0} = this page, {1} = number of pages.</summary>
        internal readonly string More;

        internal readonly string Back;

        private Texts(string modded, string more, string back) { Modded = modded; More = more; Back = back; }

        /// <param name="locale">The game's language code. English for any language not listed here.</param>
        internal static Texts For(string locale)
        {
            switch (locale)
            {
                case "de": return new Texts("Mod-Fahrzeuge ({0})", "Mehr ({0}/{1})", "Zurück");
                case "es": return new Texts("Vehículos de mods ({0})", "Más ({0}/{1})", "Volver");
                case "fr": return new Texts("Véhicules moddés ({0})", "Suivant ({0}/{1})", "Retour");
                case "it": return new Texts("Veicoli moddati ({0})", "Altri ({0}/{1})", "Indietro");
                case "ja": return new Texts("MOD車両 ({0})", "次へ ({0}/{1})", "戻る");
                case "pt-BR": return new Texts("Veículos de mods ({0})", "Mais ({0}/{1})", "Voltar");
                case "zh-Hans": return new Texts("模组车辆 ({0})", "更多 ({0}/{1})", "返回");
                default: return new Texts("Modded vehicles ({0})", "More ({0}/{1})", "Back");
            }
        }
    }
}
