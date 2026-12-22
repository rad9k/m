using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using static m0.ZeroCode.Text2GraphGrammarCompiler;
using static m0.ZeroCode.Text2GraphSessionFast;

namespace m0.ZeroCode
{
    internal sealed class Text2GraphIlEmitter
    {
        private readonly DynamicMethod method;
        private readonly ILGenerator il;

        private Text2GraphIlEmitter(string name)
        {
            method = new DynamicMethod(name, typeof(void), new[] { typeof(CompiledFrame), typeof(MatchCursor) },
                typeof(CompiledFrame), false);
            il = method.GetILGenerator();
        }

        private void Call(string operation)
        {
            var target = typeof(CompiledFrame).GetMethod(operation, BindingFlags.Instance | BindingFlags.Public)
                ?? throw new MissingMethodException(operation);
            il.Emit(OpCodes.Call, target);
        }

        private void Cursor()
        {
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarga_S, (byte)1);
        }

        private void Character(char expected, Label fail, bool sub = false)
        {
            Cursor();
            il.Emit(OpCodes.Ldc_I4, (int)expected);
            Call(nameof(CompiledFrame.Peek));
            il.Emit(OpCodes.Ldc_I4, (int)expected);
            il.Emit(OpCodes.Bne_Un, fail);
            Cursor();
            il.Emit(sub ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
            Call(nameof(CompiledFrame.Advance));
        }

        private Matcher Finish()
        {
            il.Emit(OpCodes.Ret);
            return method.CreateDelegate<Matcher>();
        }

        internal static Matcher EmitGroup(Prefix root, Rule[] rules)
        {
            var emitter = new Text2GraphIlEmitter("ZeroCode_Group");
            emitter.Dispatch(root, rules);
            return emitter.Finish();
        }

        // Siblings see the same immutable prefix snapshot. A branch may advance
        // past a SUB block, so restoring only the character offset is insufficient.
        private void Dispatch(Prefix node, Rule[] rules)
        {
            foreach (int id in node.Rules)
            {
                var nextRule = il.DefineLabel();
                var rule = rules[id];
                // Do not even enter a parameter-first rule if its mandatory
                // delimiter is absent. Hash collisions merely admit extra work.
                if (!rule.Multiline && rule.Pattern.Parameters.TryGetValue(0, out var firstParameter) &&
                    firstParameter.Suffix.Length > 0)
                {
                    long bits = 0;
                    foreach (char c in firstParameter.Suffix) bits |= 1L << c;
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldc_I8, bits);
                    Call(nameof(CompiledFrame.MayContain));
                    il.Emit(OpCodes.Brfalse, nextRule);
                }
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4, id);
                il.Emit(OpCodes.Ldarg_1);
                Call(nameof(CompiledFrame.TryRule));
                il.MarkLabel(nextRule);
            }
            if (node.Children.Count == 0) return;
            var after = il.DefineLabel();
            // An explicit space and a space skipped before a literal can both match.
            if (node.Children.TryGetValue(' ', out var space))
            {
                var saved = il.DeclareLocal(typeof(MatchCursor));
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Stloc, saved);
                var restore = il.DefineLabel();
                Character(' ', restore);
                Dispatch(space, rules);
                il.MarkLabel(restore);
                il.Emit(OpCodes.Ldloc, saved);
                il.Emit(OpCodes.Starg_S, (byte)1);
            }
            var labels = node.Children.Keys.Where(c => c != ' ').ToDictionary(c => c, _ => il.DefineLabel());
            if (labels.Count == 0) return;
            Cursor();
            il.Emit(OpCodes.Ldc_I4_0);
            Call(nameof(CompiledFrame.Peek));
            int min = labels.Keys.Min(), range = labels.Keys.Max() - min + 1;
            if (labels.Count >= 4 && range <= 256)
            {
                il.Emit(OpCodes.Ldc_I4, min);
                il.Emit(OpCodes.Sub);
                var table = Enumerable.Repeat(after, range).ToArray();
                foreach (var (c, label) in labels) table[c - min] = label;
                il.Emit(OpCodes.Switch, table);
            }
            else
            {
                var character = il.DeclareLocal(typeof(int));
                il.Emit(OpCodes.Stloc, character);
                foreach (var (c, label) in labels)
                {
                    il.Emit(OpCodes.Ldloc, character);
                    il.Emit(OpCodes.Ldc_I4, (int)c);
                    il.Emit(OpCodes.Beq, label);
                }
            }
            il.Emit(OpCodes.Br, after);
            foreach (var (first, label) in labels)
            {
                il.MarkLabel(label);
                var child = node.Children[first];
                var literal = new StringBuilder().Append(first);
                while (child.Rules.Count == 0 && child.Children.Count == 1)
                {
                    var only = child.Children.First();
                    literal.Append(only.Key);
                    child = only.Value;
                }
                Cursor();
                il.Emit(OpCodes.Ldstr, literal.ToString());
                Call(nameof(CompiledFrame.PrefixLiteral));
                il.Emit(OpCodes.Brfalse, after);
                Dispatch(child, rules);
                il.Emit(OpCodes.Br, after);
            }
            il.MarkLabel(after);
        }

        internal static Matcher EmitRule(Text2GraphGrammarCompiler grammar, Rule rule, int prefixLength)
        {
            var emitter = new Text2GraphIlEmitter("ZeroCode_Rule_" + rule.Order);
            var il = emitter.il;
            var fail = il.DefineLabel();
            emitter.Sequence(grammar, rule.Pattern, prefixLength, rule.Pattern.Text.Length, null, fail);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            emitter.Call(nameof(CompiledFrame.Accept));
            il.MarkLabel(fail);
            return emitter.Finish();
        }

        private void Sequence(Text2GraphGrammarCompiler grammar, Pattern pattern, int start, int end,
            Pattern.Repetition repeated, Label fail)
        {
            for (int at = start; at < end;)
            {
                if (pattern.Repetitions.TryGetValue(at, out var loop))
                {
                    var top = il.DefineLabel();
                    var done = il.DefineLabel();
                    var before = il.DeclareLocal(typeof(int));
                    il.MarkLabel(top);
                    Closing(loop, done);
                    Cursor();
                    Call(nameof(CompiledFrame.BeginIteration));
                    il.Emit(OpCodes.Stloc, before);
                    Sequence(grammar, pattern, loop.Start, loop.End - 2, loop, fail);
                    Cursor();
                    il.Emit(OpCodes.Ldloc, before);
                    Call(nameof(CompiledFrame.Advanced));
                    il.Emit(OpCodes.Brfalse, fail);
                    Closing(loop, done);
                    foreach (char c in loop.Separator) Character(c, fail);
                    il.Emit(OpCodes.Br, top);
                    il.MarkLabel(done);
                    at = loop.End;
                }
                else if (pattern.Parameters.TryGetValue(at, out var parameter))
                {
                    Cursor();
                    il.Emit(OpCodes.Ldc_I4, grammar.Bind(parameter, repeated));
                    Call(nameof(CompiledFrame.Parameter));
                    il.Emit(OpCodes.Brfalse, fail);
                    at = parameter.End;
                }
                else if (pattern.Text.AsSpan(at).StartsWith("\r\n"))
                {
                    Cursor();
                    Call(nameof(CompiledFrame.NewLine));
                    il.Emit(OpCodes.Brfalse, fail);
                    at += 2;
                }
                else
                {
                    bool sub = BeforeSub(pattern, at);
                    Character(pattern.Text[at], fail, sub);
                    at += sub ? 9 : 1;
                }
            }
        }

        private void Closing(Pattern.Repetition loop, Label done)
        {
            Cursor();
            il.Emit(OpCodes.Ldstr, loop.Remaining);
            Call(nameof(CompiledFrame.AtClosing));
            il.Emit(OpCodes.Brtrue, done);
        }
    }
}
