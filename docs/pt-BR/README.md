# CursorSeam

[日本語](../../README.md) · [English](../en/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Deutsch](../de/README.md) · [Français](../fr/README.md) · [Español](../es/README.md) · **Português (Brasil)**

O CursorSeam corrige a posição do ponteiro ao passar de um monitor para outro no Windows. Funciona com dois ou mais monitores, inclusive quando têm tamanhos ou resoluções diferentes.

![Disposição de monitores na vertical e na horizontal. As linhas verdes mostram onde o ponteiro pode passar.](layout.png)

## Instalação

Baixe e execute `CursorSeam-…-Setup.exe` da [versão mais recente](https://github.com/nekomimiyks/CursorSeam/releases/latest). No fim da instalação, selecione **Sim** para abrir o aplicativo ou **Não** para sair sem abri-lo. As atualizações mantêm suas configurações.

## Como usar

1. Clique em **Identificar monitores** para conferir os números. Arraste as molduras até que correspondam à posição dos monitores na sua mesa.
2. Clique em **Calibrar tamanho** e arraste uma borda ou um canto para ajustar o tamanho físico. Segure Shift ao arrastar para alinhar bordas vizinhas.
3. Clique em **Salvar configurações** e mova o ponteiro entre os monitores para conferir o resultado.

## Novidades da versão 1.1.11

O CursorSeam salva a posição e o tamanho dos monitores para cada combinação e orientação. Ao trocar de porta, ele restaura a disposição se puder identificar os monitores pelo número de série. Você pode restaurar os 30 backups automáticos mais recentes, criados antes de cada alteração.

![Calibração do tamanho](calibration.png)

Em **Sobre o aplicativo**, no canto inferior direito, você pode ver a versão em execução e abrir os aplicativos públicos no GitHub e na Microsoft Store. Se o aplicativo da Microsoft Store não iniciar, a lista será aberta no navegador padrão.

## Backup e restauração das configurações

Selecione **Salvar backup** para salvar um arquivo `.cursorseam`. Para restaurar, selecione **Restaurar backup**, escolha o arquivo e confirme. A disposição, os tamanhos físicos, a opção da bandeja e o idioma serão restaurados. Configure a inicialização com o Windows separadamente.

![Confirmação de restauração das configurações](backup.png)

## Verificação automática de atualizações

Com **Verificar atualizações automaticamente** ativado, a edição do GitHub procura novas versões logo após iniciar e uma vez por dia enquanto estiver aberta. Selecione **Atualizar** para baixar, verificar e iniciar o instalador. O instalador permite escolher se você quer criar um atalho na área de trabalho.

## Licença

[Licença MIT](../../LICENSE)
