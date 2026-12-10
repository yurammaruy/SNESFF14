using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;

namespace SnesInFF14.Windows;

/// <summary>
/// A TV "dentro do jogo": um quadrado 3D à frente do personagem, projetado na tela com o WorldToScreen do jogo.
/// A imagem do SNES é a textura da tela; o verso da TV é preto. Tudo vai para o draw list em primeiro plano (sem janela).
/// </summary>
public sealed class WorldTv
{
    private const int GridX = 16;
    private const int GridY = 12;

    private readonly Configuration config;
    private readonly IObjectTable objects;
    private readonly IGameGui gui;
    private readonly Vector2[] grid = new Vector2[(GridX + 1) * (GridY + 1)];
    private float lastHandedness = 1f;

    public WorldTv(Configuration config, IObjectTable objects, IGameGui gui)
    {
        this.config = config;
        this.objects = objects;
        this.gui = gui;
    }

    private static float Cross2(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    private bool Project(Vector3 world, out Vector2 screen)
    {
        return this.gui.WorldToScreen(world, out screen, out _);
    }

    /// <summary>Desenha a TV. <paramref name="tex"/> nulo = tela preta (sem jogo).</summary>
    public void Draw(ImDrawListPtr draw, IDalamudTextureWrap? tex, float aspect, float dim)
    {
        var player = this.objects.LocalPlayer;
        if (player == null)
        {
            return;
        }

        var p = player.Position;
        var rot = player.Rotation;
        var side = this.config.TvSide ? -1f : 1f;
        var f = new Vector3(MathF.Sin(rot), 0f, MathF.Cos(rot)) * side;
        var up = Vector3.UnitY;
        var width = Math.Clamp(this.config.TvWidth, 0.5f, 12f);
        var height = width / Math.Max(0.5f, aspect);
        var center = p + (f * Math.Clamp(this.config.TvDistance, 0.5f, 25f)) + (up * Math.Clamp(this.config.TvHeight, -2f, 10f));

        // Calibra a "mão" do sistema de coordenadas olhando um triângulo no chão (visto de cima, a orientação na tela é fixa).
        var handed = this.lastHandedness;
        if (this.Project(p, out var ga) && this.Project(p + new Vector3(2f, 0f, 0f), out var gb) && this.Project(p + new Vector3(0f, 0f, 2f), out var gc))
        {
            var area = Cross2(gb - ga, gc - gb);
            if (area != 0f)
            {
                handed = MathF.Sign(area);
                this.lastHandedness = handed;
            }
        }

        // Escolhe o sentido do eixo "direita" para que, visto de frente (do personagem), a imagem saia sem espelhar.
        var r0 = new Vector3(f.Z, 0f, -f.X);
        var n0 = Vector3.Cross(r0 * width, -up * height);
        var q0 = MathF.Sign(Vector3.Dot(n0, -f));
        var k = (-handed * q0) > 0f ? 1f : -1f;
        var r = r0 * k;

        var hw = r * (width * 0.5f);
        var hh = up * (height * 0.5f);
        var tl = center - hw + hh;
        var tr = center + hw + hh;
        var br = center + hw - hh;
        var bl = center - hw - hh;

        var m = height * 0.09f;
        var hwB = r * ((width * 0.5f) + m);
        var hhB = up * ((height * 0.5f) + m);
        if (!this.Project(center - hwB + hhB, out var oTl) || !this.Project(center + hwB + hhB, out var oTr) ||
            !this.Project(center + hwB - hhB, out var oBr) || !this.Project(center - hwB - hhB, out var oBl) ||
            !this.Project(tl, out var sTl) || !this.Project(tr, out var sTr) || !this.Project(br, out var sBr) || !this.Project(bl, out var sBl))
        {
            return; // atrás da câmera
        }

        var front = Cross2(sTr - sTl, sBr - sTr) > 0f;

        if (!front)
        {
            // Verso da TV: tudo preto.
            draw.AddQuadFilled(oTl, oTr, oBr, oBl, 0xFF0A0A0A);
            draw.AddQuad(oTl, oTr, oBr, oBl, 0xFF1C1C1C, 2f);
            return;
        }

        // Gabinete e moldura dourada fina.
        draw.AddQuadFilled(oTl, oTr, oBr, oBl, 0xFF1B2229);
        draw.AddQuad(oTl, oTr, oBr, oBl, 0xFF0A0A0A, 3f);
        draw.AddQuad(oTl, oTr, oBr, oBl, 0xFF3A4A58, 1.2f);
        draw.AddQuadFilled(sTl, sTr, sBr, sBl, 0xFF000000);

        if (tex != null)
        {
            // Malha de pequenos quadriláteros: cada ponto é projetado, então a perspectiva fica correta.
            for (var iy = 0; iy <= GridY; iy++)
            {
                for (var ix = 0; ix <= GridX; ix++)
                {
                    var u = ix / (float)GridX;
                    var v = iy / (float)GridY;
                    var pt = tl + ((tr - tl) * u) + ((bl - tl) * v);
                    this.grid[(iy * (GridX + 1)) + ix] = this.Project(pt, out var sp) ? sp : sTl;
                }
            }

            var mirror = this.config.TvMirror;
            var flip = this.config.TvFlipV;
            for (var iy = 0; iy < GridY; iy++)
            {
                for (var ix = 0; ix < GridX; ix++)
                {
                    var a = this.grid[(iy * (GridX + 1)) + ix];
                    var b = this.grid[(iy * (GridX + 1)) + ix + 1];
                    var c = this.grid[((iy + 1) * (GridX + 1)) + ix + 1];
                    var d = this.grid[((iy + 1) * (GridX + 1)) + ix];

                    var u0 = ix / (float)GridX;
                    var u1 = (ix + 1) / (float)GridX;
                    var v0 = iy / (float)GridY;
                    var v1 = (iy + 1) / (float)GridY;
                    if (mirror)
                    {
                        (u0, u1) = (1f - u0, 1f - u1);
                    }

                    if (flip)
                    {
                        (v0, v1) = (1f - v0, 1f - v1);
                    }

                    draw.AddImageQuad(tex.Handle, a, b, c, d, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), 0xFFFFFFFF);
                }
            }
        }

        // Brilho leve de vidro (faixa clara no alto) e escurecimento quando pausado.
        var glossA = 0x14FFFFFFu;
        draw.AddQuadFilled(sTl, sTr, Vector2.Lerp(sTr, sBr, 0.28f), Vector2.Lerp(sTl, sBl, 0.28f), glossA);
        if (dim > 0.01f)
        {
            draw.AddQuadFilled(sTl, sTr, sBr, sBl, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, Math.Clamp(dim, 0f, 1f))));
        }
    }
}
