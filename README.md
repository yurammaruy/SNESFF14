<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

Plugin Dalamud que roda um emulador de SNES (libretro + snes9x) numa **TV dentro do jogo, à frente do seu personagem**, para passar o tempo em esperas (fila de duty, crafts longos, etc.). Tudo é HUD desenhado sobre o jogo, sem janelas.

> **Aviso:** plugins Dalamud não são oficialmente permitidos pela Square Enix. Use por sua conta e risco.
> Este projeto **não inclui ROMs nem BIOS**. Use apenas ROMs que você tem direito de usar.

## Instalação

1. No jogo: `/xlsettings` → aba **Experimental** → **Custom Plugin Repositories**.
2. Adicione esta URL e salve:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Abra `/xlplugins` → **All Plugins**, procure **SNES in FF14** e instale.

## Uso

- `/snes` abre/minimiza o emulador. `/snes <caminho da rom>` abre uma ROM direto. `/snes pause` pausa/continua.
- Na primeira vez: **OPÇÕES → Baixar core do libretro** (baixa o `snes9x_libretro.dll` oficial de buildbot.libretro.com, só quando você clica).
- Coloque suas ROMs na pasta de ROMs (criada automaticamente; o botão **PASTA DE ROMS** do menu abre ela) e escolha o jogo na lista.
- A TV aparece **no mundo do jogo, à frente do personagem**. Nas opções: distância, altura e tamanho. O verso da TV é preto. **GIRAR** coloca a TV do lado oposto do personagem.
- A **barra de botões fica fixa na parte de baixo da tela**, como os botões da TV: LED (clique para dedicar/soltar o teclado), volume, **MENU**, **OPÇÕES**, **GIRAR** e **MINIMIZAR**. Passe o mouse sobre um botão para ver a descrição.
- **Teclado:** enquanto captura, as teclas vão só para o SNES e não movem o personagem. Clicar fora do HUD devolve o teclado ao jogo.
- **Esc minimiza**: pausa, silencia e deixa um ícone de controle no canto; clique nele para voltar (dá para arrastá-lo).
- **Idioma:** português por padrão. Em OPÇÕES → IDIOMA troque entre português, inglês, japonês, alemão, francês, chinês e coreano.
- Estados salvos e save RAM ficam na pasta de configuração do plugin, por ROM.

## Compilar

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## Publicar uma versão

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

O workflow compila, cria o release com `latest.zip` e atualiza o `repo.json`.

## Licença

O plugin é distribuído por você sob a licença que escolher. O core snes9x tem licença própria (não comercial) e é baixado separadamente, não redistribuído aqui.
