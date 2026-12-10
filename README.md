<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

# SNES in FF14

Plugin Dalamud que roda um emulador de SNES (libretro + snes9x) numa janela dentro do FFXIV, para passar o tempo em esperas (fila de duty, crafts longos, etc.).

Enquanto a janela está **capturando**, o teclado fica dedicado ao emulador e não move o personagem. **Esc** minimiza o jogo (pausa e silencia) e devolve o teclado ao FFXIV; clicar fora da janela também devolve o teclado.

> **Aviso:** plugins Dalamud não são oficialmente permitidos pela Square Enix. Use por sua conta e risco.
> Este projeto **não inclui ROMs nem BIOS**. Use apenas ROMs que você tem direito de usar.

## Instalação

1. No jogo: `/xlsettings` → aba **Experimental** → **Custom Plugin Repositories**.
2. Adicione esta URL e salve (ícone de +, depois o de disquete):

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Abra `/xlplugins` → **All Plugins**, procure **SNES in FF14** e instale.

## Uso

- `/snes` abre/minimiza o emulador. `/snes <caminho da rom>` abre uma ROM direto. `/snes pause` pausa/continua.
- Na primeira vez: **OPCOES > Baixar core do libretro** (baixa o `snes9x_libretro.dll` oficial de buildbot.libretro.com, só quando você clica).
- Coloque suas ROMs na pasta de ROMs (o plugin cria sozinho; o botão **PASTA DE ROMS** abre ela) e escolha o jogo na lista.
- A janela é uma **TV de tubo** sem barra de título: arraste pela faixa de cima da moldura para mover e pelo canto de baixo para redimensionar. A tela é preta; **sem jogo carregado o menu fica sempre visível**. Com um jogo rodando, **clique na tela** para abrir o menu (o jogo pausa enquanto ele está aberto).
- **Teclado:** enquanto o emulador captura, as teclas vão só para o jogo de SNES. O jogo de SNES é controlado só pelo teclado; enquanto captura, o plugin também bloqueia teclado e controle para o FFXIV.
- **Esc minimiza**: o jogo pausa, o som zera e um pequeno ícone de controle fica pulsando no canto inferior direito. Clique nele para voltar de onde parou; **arraste-o** para mudar de lugar.
- Na faixa de baixo da TV: LED de estado (verde = teclado no emulador), volume e três botões (menu, opções, minimizar).
- As opções abrem pelo **botão azul da TV**, num HUD desenhado sobre o jogo ao lado da TV (não é uma janela), com distância, altura e dimensões da TV, botão **girar tela** (normal, espelhada, invertida, 180° e verso preto), volume, opacidade e teclas.
- Em **OPCOES** dá para remapear o teclado, usar a escala inteira e ajustar volume e opacidade.
- Estados salvos e save RAM ficam na pasta de configuração do plugin, por ROM.

## Compilar

Requer o SDK .NET indicado pelo `Dalamud.NET.Sdk` e o Dalamud instalado via XIVLauncher.

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## Publicar uma versão

```
git tag v0.1.0.0
git push origin v0.1.0.0
```

O workflow compila, cria o release com `latest.zip` e atualiza o `repo.json`.

## Licença

O plugin é distribuído por você sob a licença que escolher. O core snes9x tem licença própria (não comercial) e é baixado separadamente, não redistribuído aqui.
