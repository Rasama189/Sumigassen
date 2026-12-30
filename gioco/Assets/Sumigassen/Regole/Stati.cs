using System;

namespace Sumi.Regole
{
    /// <summary>
    /// Ciò che può durare qualche secondo addosso a un combattente. Prima quelli subiti, poi quelli che ci si dà da soli.
    /// Ogni stato è un istante di fine: vale finché non è passato.
    /// </summary>
    public enum Stato
    {
        Nessuno,
        Silenziato, Esausto, Accecato, NelFumo, Terrorizzato, Invertito, Distorto, NelBuio, Debole, Appesantito, PesoOceano, NienteCure, Burattino, Sospeso, Incatenato, CaricaStatica, Sanguina, Condannato, Maledetto, Fulminato,
        Invisibile, Indurito, Specchio, ParataDelVento, Deviazione, CampoElettrico, SangueDiVetro, ScudoVoltaico, EgidaSolare, Potenziato, Inarrestabile, CorpoDiFulmine, DoppiaForma, QuartoStato, TempestaDiSpade, Colosso, Avatar, Frenesia, Abisso, InVolo, LegameDiVita, Rigenera, Respira, Angelo, MondoRiflesso
    }

    /// <summary>Gli stati di un combattente. I campi sono separati perché la rete trasmetta solo quelli che cambiano.</summary>
    [Serializable]
    public struct Stati
    {
        public const int Quanti = 45;
        public const Stato UltimoSubito = Stato.Fulminato;

        public uint d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11, d12, d13, d14, d15, d16, d17, d18, d19, d20, d21, d22, d23, d24, d25, d26, d27, d28, d29, d30, d31, d32, d33, d34, d35, d36, d37, d38, d39, d40, d41, d42, d43, d44, d45;

        public uint this[Stato s]
        {
            readonly get => (int)s switch
            {
                1 => d1,
                2 => d2,
                3 => d3,
                4 => d4,
                5 => d5,
                6 => d6,
                7 => d7,
                8 => d8,
                9 => d9,
                10 => d10,
                11 => d11,
                12 => d12,
                13 => d13,
                14 => d14,
                15 => d15,
                16 => d16,
                17 => d17,
                18 => d18,
                19 => d19,
                20 => d20,
                21 => d21,
                22 => d22,
                23 => d23,
                24 => d24,
                25 => d25,
                26 => d26,
                27 => d27,
                28 => d28,
                29 => d29,
                30 => d30,
                31 => d31,
                32 => d32,
                33 => d33,
                34 => d34,
                35 => d35,
                36 => d36,
                37 => d37,
                38 => d38,
                39 => d39,
                40 => d40,
                41 => d41,
                42 => d42,
                43 => d43,
                44 => d44,
                45 => d45,
                _ => 0
            };
            set
            {
                switch ((int)s)
                {
                    case 1: d1 = value; break;
                    case 2: d2 = value; break;
                    case 3: d3 = value; break;
                    case 4: d4 = value; break;
                    case 5: d5 = value; break;
                    case 6: d6 = value; break;
                    case 7: d7 = value; break;
                    case 8: d8 = value; break;
                    case 9: d9 = value; break;
                    case 10: d10 = value; break;
                    case 11: d11 = value; break;
                    case 12: d12 = value; break;
                    case 13: d13 = value; break;
                    case 14: d14 = value; break;
                    case 15: d15 = value; break;
                    case 16: d16 = value; break;
                    case 17: d17 = value; break;
                    case 18: d18 = value; break;
                    case 19: d19 = value; break;
                    case 20: d20 = value; break;
                    case 21: d21 = value; break;
                    case 22: d22 = value; break;
                    case 23: d23 = value; break;
                    case 24: d24 = value; break;
                    case 25: d25 = value; break;
                    case 26: d26 = value; break;
                    case 27: d27 = value; break;
                    case 28: d28 = value; break;
                    case 29: d29 = value; break;
                    case 30: d30 = value; break;
                    case 31: d31 = value; break;
                    case 32: d32 = value; break;
                    case 33: d33 = value; break;
                    case 34: d34 = value; break;
                    case 35: d35 = value; break;
                    case 36: d36 = value; break;
                    case 37: d37 = value; break;
                    case 38: d38 = value; break;
                    case 39: d39 = value; break;
                    case 40: d40 = value; break;
                    case 41: d41 = value; break;
                    case 42: d42 = value; break;
                    case 43: d43 = value; break;
                    case 44: d44 = value; break;
                    case 45: d45 = value; break;
                }
            }
        }

        public static bool Negativo(Stato s) => s != Stato.Nessuno && s <= UltimoSubito;

        public static string Nome(Stato s) => s switch
        {
            Stato.Silenziato => "Silenziato",
            Stato.Esausto => "Senza forze",
            Stato.Accecato => "Accecato",
            Stato.NelFumo => "Nel fumo",
            Stato.Terrorizzato => "Terrorizzato",
            Stato.Invertito => "Comandi invertiti",
            Stato.Distorto => "Visione distorta",
            Stato.NelBuio => "Nel buio",
            Stato.Debole => "Indebolito",
            Stato.Appesantito => "Non salta e non scatta",
            Stato.PesoOceano => "Peso dell'oceano",
            Stato.NienteCure => "Niente cure",
            Stato.Burattino => "Burattino",
            Stato.Sospeso => "Sospeso",
            Stato.Incatenato => "Incatenato",
            Stato.CaricaStatica => "Carica statica",
            Stato.Sanguina => "Sanguina",
            Stato.Condannato => "Condannato",
            Stato.Maledetto => "Maledetto",
            Stato.Fulminato => "Fulminato",
            Stato.Invisibile => "Invisibile",
            Stato.Indurito => "Indurito",
            Stato.Specchio => "Specchio",
            Stato.ParataDelVento => "Parata del vento",
            Stato.Deviazione => "Devia i colpi",
            Stato.CampoElettrico => "Campo elettrico",
            Stato.SangueDiVetro => "Sangue di vetro",
            Stato.ScudoVoltaico => "Scudo voltaico",
            Stato.EgidaSolare => "Egida solare",
            Stato.Potenziato => "Potenziato",
            Stato.Inarrestabile => "Inarrestabile",
            Stato.CorpoDiFulmine => "Corpo di fulmine",
            Stato.DoppiaForma => "Doppia forma",
            Stato.QuartoStato => "Quarto stato",
            Stato.TempestaDiSpade => "Tempesta di spade",
            Stato.Colosso => "Colosso",
            Stato.Avatar => "Avatar",
            Stato.Frenesia => "Frenesia",
            Stato.Abisso => "Nell'abisso",
            Stato.InVolo => "In volo",
            Stato.LegameDiVita => "Legame di vita",
            Stato.Rigenera => "Rigenera",
            Stato.Respira => "Respiro profondo",
            Stato.Angelo => "Angelo",
            Stato.MondoRiflesso => "Mondo riflesso",
            _ => ""
        };
    }
}
