# Keyboard Layout Switcher

Utilitário para Windows x64 que escolhe o layout pelo teclado físico que enviou a última tecla. O modo ABC usa o IME coreano com letras latinas. Ele continua diferente do EUA Internacional, que permite usar acentos e teclas mortas.

## Uso

1. Baixe o pacote **win-x64** em **Releases**, extraia o ZIP e abra `KeyboardLayoutSwitcher.exe`. A versão distribuída inclui o .NET. Confira se os dois layouts aparecem como **OK**. Se faltar algum, adicione EUA Internacional ou o Microsoft IME coreano nas opções de idioma do Windows e clique em **Atualizar**.
2. Clique no campo de teste. Ao trocar de teclado, toque em Shift, solte e espere a indicação do modo. No mini, digite `rk` e espaço. O resultado esperado no coreano de duas séries é **가**. Repita no Logitech para obter **rk**.
3. Minimize para continuar usando com outros programas. Dê dois cliques no ícone da bandeja para voltar ou use o botão direito para pausar ou sair. O X encerra o app.

| Modelo inicial | Identificador | Modo |
| --- | --- | --- |
| Logitech G Pro | VID_046D&PID_C339 | EUA Internacional |
| Mini Bluetooth | VID&0204E8_PID&7021 | Coreano · 한글 |

## Configurar um teclado

O topo mostra o **Último teclado usado**. A lista **Teclado para configurar** mantém a seleção enquanto você digita em outros teclados. O nome, o modo e o indicador de conexão pertencem à regra selecionada. Alterar o nome muda apenas o rótulo.

Para usar ABC, selecione o mini na lista, escolha **Coreano · ABC** e clique em **Salvar**. Para adicionar outro modelo, clique em **Detectar teclado**, pressione Shift nele, escolha nome e modo e salve. **Ignorar** desativa a regra. A lista inclui regras de dispositivos desconectados.

As regras ficam em `%LocalAppData%\KeyboardLayoutSwitcher\teclados.json` após salvar. Não há histórico de teclas nem gravação do texto de teste. Modelos com o mesmo VID/PID compartilham a regra. Quando o dispositivo não fornece esses identificadores, o app usa o caminho de dispositivo.

## Comportamento e limites

- O Raw Input identifica a origem sem bloquear a digitação. A primeira tecla pode chegar antes da troca. Usar Shift como primeiro toque evita inserir uma letra no layout anterior.
- O app usa o layout EUA Internacional instalado mesmo quando associado ao idioma português. O modo coreano é consultado no campo em foco, inclusive quando o layout já é coreano. Quando a leitura diverge do modo escolhido, o app envia 한/영 e verifica o resultado. Se o modo não for confirmado, evita repetir a alternância a cada letra.
- Alguns campos, navegadores, jogos e janelas elevadas podem recusar a troca ou reportar incorretamente o modo. Confira A/가 no Windows. Pause o app para selecionar um modo manualmente. Ao usar atalhos, solte os modificadores e toque em Shift de novo.
- Dispositivos sem regra não solicitam mudanças. A troca depende de uma tecla física, não do simples ato de ligar um teclado.

## Desenvolvimento

No Windows com SDK .NET 10, execute `dotnet run`. Para listar o estado dos modelos configurados, use `dotnet run --project tests -- --devices`.

Para testar a troca entre processos, feche a instância normal e execute `dotnet run --project tests`. Mantenha a janela de teste em foco até terminar. O teste usa os layouts instalados, digita rk e espaço por códigos de tecla em um campo WinForms, confere o texto e o estado de conversão e tenta restaurar o layout inicial. Não simula dispositivos físicos.

Gere o executável independente com o comando abaixo.

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:EnableCompressionInSingleFile=true --source https://api.nuget.org/v3/index.json -o dist
```
