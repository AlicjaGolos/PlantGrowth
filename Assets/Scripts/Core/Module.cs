using System;
using System.Globalization;
using System.Linq;

namespace PlantGrowth.Core
{
    public readonly struct Module
    {
        public readonly char Symbol;
        public readonly float[] Params;
        public readonly int Birth;

        public Module(char symbol, params float[] parameters)
        {
            Symbol = symbol;
            Params = parameters ?? Array.Empty<float>();
            Birth = 0;
        }
        private Module(char symbol, float[] parameters, int birth)
        {
            Symbol = symbol;
            Params = parameters;
            Birth = birth;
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

        public Module WithBirth(int birth) => new Module(Symbol, Params, birth);


    }
}
