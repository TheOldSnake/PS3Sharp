using System.Collections.Immutable;
using System.Text;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators
{
    internal static class ShaderGeneratorHelpers
    {
        private static ReadOnlySpan<char> Swizzle => ['x', 'y', 'z', 'w'];

        internal static char GetChannel(int index) => Swizzle[index & 3];

        internal static void AppendIndexedSwizzle(StringBuilder destination, int x, int y, int z, int w, bool appendDot)
        {
            char xChannel = Swizzle[x & 3];
            char yChannel = Swizzle[y & 3];
            char zChannel = Swizzle[z & 3];
            char wChannel = Swizzle[w & 3];

            if (appendDot)
            {
                destination.AppendFormat(".{0}{1}{2}{3}", xChannel, yChannel, zChannel, wChannel);
            }
            else
            {
                destination.AppendFormat("{0}{1}{2}{3}", xChannel, yChannel, zChannel, wChannel);
            }
        }

        internal static void AppendMaskedSwizzle(StringBuilder destination, bool x, bool y, bool z, bool w, bool appendDot)
        {
            if (appendDot && (x || y || z || w))
            {
                destination.Append('.');
            }

            if (x)
            {
                destination.Append('x');
            }

            if (y)
            {
                destination.Append('y');
            }

            if (z)
            {
                destination.Append('z');
            }

            if (w)
            {
                destination.Append('w');
            }
        }

        internal static void Abs(StringBuilder destination)
        {
            destination.Insert(0, "abs(");
            destination.Append(')');
        }

        internal static void Negate(StringBuilder destination)
        {
            destination.Insert(0, "-(");
            destination.Append(')');
        }


        internal static void Clamp(StringBuilder destination)
        {
            destination.Insert(0, "clamp(");
            destination.Append(", 0.0f, 1.0f)");
        }

        internal static void Scale(StringBuilder destination, float scale)
        {
            destination.Insert(0, "(");
            destination.AppendFormat(" * {0:f3}f)", scale);
        }

        internal static void AppendMainCgIndentation(StringBuilder destination)
        {
            // Indentation
            destination.Append("    ");
        }
    }
}
