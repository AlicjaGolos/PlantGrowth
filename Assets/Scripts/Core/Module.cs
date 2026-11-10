using System;
using System.Globalization;
using System.Linq;

namespace PlantGrowth.Core
{
    public readonly struct Module
    {
        public readonly char Symbol;
        public readonly float[] Params;

        public Module(char symbol, params float[] parameters)
        {
            Symbol = symbol;
            Params = parameters ?? Array.Empty<float>();
        }

        public bool HasParams => Params != null && Params.Length > 0;

        public override string ToString()
        {
            if (!HasParams)
            {
                return Symbol.ToString();
            }

            var values = Params.Select(p => p.ToString(CultureInfo.InvariantCulture));
            return $"{Symbol}({string.Join(",", values)})";
        }



    }
}
