namespace KeyboardLayoutSwitcher;

// Todos os pedidos e continuações rodam no loop de mensagens do WinForms.
sealed class Switcher(Action<string> report)
{
    (string Id, Mode Mode, Target Target) active;
    long generation;
    bool busy, uncertain;
    long checkAfter;

    public void Cancel()
    {
        generation++;
        active = default;
        busy = uncertain = false;
    }

    public void Input(string id, Rule rule, Layouts layouts)
    {
        var target = Target.Current();
        if (rule.Mode == Mode.Ignore || target == default)
        {
            Cancel();
            report(rule.Mode == Mode.Ignore ? "Sem troca automática" : "Sem campo em foco");
            return;
        }

        var layout = rule.Mode == Mode.International ? layouts.International : layouts.Korean;
        var next = (id, rule.Mode, target);
        bool superseded = busy && active.Target == target && active != next;
        if (active != next)
        {
            Cancel();
            active = next;
        }
        else if (busy || (Environment.TickCount64 < checkAfter && target.Layout == layout)) return;

        if (layout == 0)
        {
            report("Layout ausente. Confira os idiomas do Windows e atualize a lista.");
            return;
        }
        busy = true;
        _ = ApplyAsync(target, layout, rule.Mode, ++generation, superseded);
    }

    async Task ApplyAsync(Target target, nint layout, Mode mode, long request, bool superseded)
    {
        bool Current() => request == generation && target == Target.Current();
        bool Ready() => Current() && target.Layout == layout;
        bool hangul = mode == Mode.Hangul;
        bool Matches(int? value) => value.HasValue && ((value.Value & 1) != 0) == hangul;
        string success = hangul ? "Coreano · 한글" : "Coreano · ABC";

        try
        {
            if (!Current()) return;
            if (target.Layout != layout || superseded)
            {
                uncertain = false;
                if (!target.Request(layout))
                {
                    report("O Windows recusou a troca de layout.");
                    return;
                }
                // Um pedido anterior pode ainda estar na fila da mesma janela.
                if (superseded) await Task.Delay(40);
                for (int i = 0; i < 20 && !Ready(); i++)
                {
                    await Task.Delay(25);
                    if (!Current()) return;
                }
                if (!Ready())
                {
                    report("A janela não confirmou a troca de layout.");
                    return;
                }
                if (mode != Mode.International) await Task.Delay(70);
            }
            if (!Ready()) return;
            if (mode == Mode.International)
            {
                report("EUA Internacional");
                return;
            }

            var flags = target.Conversion();
            if (!Ready()) return;
            if (flags == null)
            {
                report("Modo indisponível neste campo. Use 한/영 para alternar.");
                return;
            }

            if (!Matches(flags) && !uncertain)
            {
                // Uma única tentativa por transição. Não inverter repetidamente
                // quando o campo devolve sempre o mesmo valor.
                if (!target.Toggle(layout))
                {
                    if (Current()) report("Solte os atalhos e pressione Shift para tentar novamente.");
                    return;
                }
                uncertain = true;
                await Task.Delay(150);
                if (!Ready()) return;
                flags = target.Conversion();
            }
            if (!Ready()) return;
            if (Matches(flags))
            {
                uncertain = false;
                report(success);
            }
            else report("Modo não confirmado. Confira A/가 ou use 한/영.");
        }
        finally
        {
            if (request == generation)
            {
                busy = false;
                checkAfter = Environment.TickCount64 + 350;
            }
        }
    }
}
