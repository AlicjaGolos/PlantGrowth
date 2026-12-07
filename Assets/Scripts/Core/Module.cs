using System;
using System.Globalization;
using System.Linq;

namespace PlantGrowth.Core
{
    /// <summary>
    /// A single L-system module: a symbol, optional numeric parameters and the iteration
    /// in which the module was created (used to animate smooth growth).
    /// </summary>
    public readonly struct Module
    {
        /// <summary>Symbol interpreted by the turtle, e.g. 'F', '+', '['.</summary>
        public readonly char Symbol;

        /// <summary>Numeric parameters reserved for parametric L-systems.</summary>
        public readonly float[] Params;

        /// <summary>Iteration in which the module was created (0 = axiom).</summary>
        public readonly int Birth;

        public Module(char symbol, params float[] parameters)
            : this(symbol, parameters ?? Array.Empty<float>(), 0)
        {
        }

        private Module(char symbol, float[] parameters, int birth)
        {
            Symbol = symbol;
            Params = parameters;
            Birth = birth;
        }

        public bool HasParams => Params != null && Params.Length > 0;

        /// <summary>Returns a copy of this module with a different birth iteration.</summary>
        public Module WithBirth(int birth) => new Module(Symbol, Params, birth);

        public override string ToString()
        {
            if (!HasParams)
                return Symbol.ToString();

            var values = Params.Select(p => p.ToString(CultureInfo.InvariantCulture));
            return $"{Symbol}({string.Join(",", values)})";
        }
    }
}
