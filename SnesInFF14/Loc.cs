using System;
using System.Collections.Generic;

namespace SnesInFF14;

/// <summary>
/// Textos do plugin em 7 idiomas: português (padrão), inglês, japonês, alemão, francês, chinês e coreano.
/// Os textos do OSD em alfabeto latino são em MAIÚSCULAS e sem acentos (a fonte monoespaçada do OSD não tem acentos).
/// </summary>
public static class Loc
{
    public static readonly string[] Codes = { "pt", "en", "ja", "de", "fr", "zh", "ko" };

    public static string Lang { get; set; } = "pt";

    /// <summary>Japonês, chinês e coreano usam a fonte padrão do Dalamud (a monoespaçada não tem esses caracteres).</summary>
    public static bool IsCjk => Lang is "ja" or "zh" or "ko";

    public static string Next()
    {
        var i = Array.IndexOf(Codes, Lang);
        Lang = Codes[(i + 1 + Codes.Length) % Codes.Length];
        return Lang;
    }

    public static string T(string key)
    {
        var i = Math.Max(0, Array.IndexOf(Codes, Lang));
        return Table.TryGetValue(key, out var arr) ? arr[i] : key;
    }

    /// <summary>Mensagens "@chave" ou "@chave|detalhe" (vindas do emulador) viram texto no idioma atual.</summary>
    public static string Resolve(string msg)
    {
        if (msg.Length == 0 || msg[0] != '@')
        {
            return msg;
        }

        var sep = msg.IndexOf('|');
        if (sep < 0)
        {
            return T(msg[1..]);
        }

        return T(msg[1..sep]) + ": " + msg[(sep + 1)..];
    }

    private static readonly Dictionary<string, string[]> Table = new()
    {
        // ordem: pt, en, ja, de, fr, zh, ko
        ["bar.menu"] = new[] { "MENU", "MENU", "メニュー", "MENUE", "MENU", "菜单", "메뉴" },
        ["bar.options"] = new[] { "OPCOES", "OPTIONS", "設定", "OPTIONEN", "OPTIONS", "设置", "설정" },
        ["bar.turn"] = new[] { "GIRAR", "TURN", "反対側", "DREHEN", "TOURNER", "换边", "반대편" },
        ["bar.minimize"] = new[] { "MINIMIZAR", "MINIMIZE", "最小化", "MINIMIEREN", "REDUIRE", "最小化", "최소화" },
        ["tip.menu"] = new[] { "Menu / trocar jogo", "Menu / change game", "メニュー / ゲームを変更", "Menue / Spiel wechseln", "Menu / changer de jeu", "菜单 / 更换游戏", "메뉴 / 게임 변경" },
        ["tip.options"] = new[] { "Opcoes: TV, volume, teclas", "Options: TV, volume, keys", "設定: テレビ・音量・キー", "Optionen: TV, Lautstaerke, Tasten", "Options : TV, volume, touches", "设置：电视、音量、按键", "설정: TV, 볼륨, 키" },
        ["tip.turn"] = new[] { "Girar tela (TV para o outro lado do personagem)", "Turn screen (TV to the other side of the character)", "画面を反転（テレビをキャラの反対側へ）", "Bildschirm drehen (TV auf die andere Seite der Figur)", "Tourner l'ecran (TV de l'autre cote du personnage)", "换边（电视移到角色另一侧）", "화면 전환 (TV를 캐릭터 반대편으로)" },
        ["tip.minimize"] = new[] { "Minimizar (Esc)", "Minimize (Esc)", "最小化 (Esc)", "Minimieren (Esc)", "Reduire (Echap)", "最小化 (Esc)", "최소화 (Esc)" },
        ["tip.volume"] = new[] { "Volume", "Volume", "音量", "Lautstaerke", "Volume", "音量", "볼륨" },
        ["tip.led_on"] = new[] { "Teclado dedicado ao SNES (clique para soltar)", "Keyboard dedicated to the SNES (click to release)", "キーボードはSNES専用です（クリックで解除）", "Tastatur gehoert dem SNES (Klick zum Freigeben)", "Clavier dedie au SNES (cliquer pour liberer)", "键盘已专用于SNES（点击释放）", "키보드가 SNES 전용입니다 (클릭하여 해제)" },
        ["tip.led_off"] = new[] { "Clique para dedicar o teclado ao SNES", "Click to dedicate the keyboard to the SNES", "クリックでキーボードをSNES専用にします", "Klicken, um die Tastatur dem SNES zu geben", "Cliquer pour dedier le clavier au SNES", "点击将键盘专用于SNES", "클릭하여 키보드를 SNES 전용으로 설정" },

        ["menu.continue"] = new[] { "> CONTINUAR", "> CONTINUE", "> 続ける", "> WEITER", "> CONTINUER", "> 继续", "> 계속" },
        ["menu.swap"] = new[] { "TROCAR JOGO", "CHANGE GAME", "ゲームを変更", "SPIEL WECHSELN", "CHANGER DE JEU", "更换游戏", "게임 변경" },
        ["menu.save"] = new[] { "SALVAR ESTADO", "SAVE STATE", "ステートセーブ", "STATUS SPEICHERN", "SAUVEGARDER", "保存进度", "상태 저장" },
        ["menu.load"] = new[] { "CARREGAR ESTADO", "LOAD STATE", "ステートロード", "STATUS LADEN", "CHARGER", "读取进度", "상태 불러오기" },
        ["menu.reset"] = new[] { "REINICIAR", "RESET", "リセット", "NEUSTART", "REDEMARRER", "重置", "재시작" },
        ["menu.turn"] = new[] { "GIRAR TELA", "TURN SCREEN", "画面を反転", "BILDSCHIRM DREHEN", "TOURNER L'ECRAN", "换边", "화면 전환" },
        ["menu.minimize"] = new[] { "MINIMIZAR", "MINIMIZE", "最小化", "MINIMIEREN", "REDUIRE", "最小化", "최소화" },
        ["menu.quit"] = new[] { "ENCERRAR JOGO", "QUIT GAME", "ゲームを終了", "SPIEL BEENDEN", "QUITTER LE JEU", "结束游戏", "게임 종료" },
        ["menu.open_file"] = new[] { "ABRIR ARQUIVO...", "OPEN FILE...", "ファイルを開く...", "DATEI OEFFNEN...", "OUVRIR UN FICHIER...", "打开文件...", "파일 열기..." },
        ["menu.rom_folder"] = new[] { "PASTA DE ROMS", "ROM FOLDER", "ROMフォルダ", "ROM-ORDNER", "DOSSIER DES ROMS", "ROM文件夹", "ROM 폴더" },
        ["menu.back"] = new[] { "< VOLTAR", "< BACK", "< 戻る", "< ZURUECK", "< RETOUR", "< 返回", "< 뒤로" },
        ["menu.title_pick"] = new[] { "-- ESCOLHA UM JOGO --", "-- CHOOSE A GAME --", "-- ゲームを選択 --", "-- SPIEL WAEHLEN --", "-- CHOISISSEZ UN JEU --", "-- 选择游戏 --", "-- 게임 선택 --" },
        ["menu.title_menu"] = new[] { "-- MENU --", "-- MENU --", "-- メニュー --", "-- MENUE --", "-- MENU --", "-- 菜单 --", "-- 메뉴 --" },
        ["note.download_core"] = new[] { "BAIXE O CORE EM OPCOES", "DOWNLOAD THE CORE IN OPTIONS", "設定でコアをダウンロード", "CORE IN OPTIONEN LADEN", "TELECHARGEZ LE CORE DANS OPTIONS", "请在设置中下载核心", "설정에서 코어를 다운로드하세요" },
        ["note.error"] = new[] { "ERRO: ", "ERROR: ", "エラー: ", "FEHLER: ", "ERREUR : ", "错误：", "오류: " },
        ["note.no_roms1"] = new[] { "NENHUMA ROM NA PASTA.", "NO ROMS IN THE FOLDER.", "フォルダにROMがありません。", "KEINE ROMS IM ORDNER.", "AUCUNE ROM DANS LE DOSSIER.", "文件夹中没有ROM。", "폴더에 ROM이 없습니다." },
        ["note.no_roms2"] = new[] { "USE \"PASTA DE ROMS\" E COPIE", "USE \"ROM FOLDER\" AND COPY", "「ROMフォルダ」を開いて", "NUTZE \"ROM-ORDNER\" UND KOPIERE", "OUVREZ \"DOSSIER DES ROMS\"", "点击“ROM文件夹”并复制", "\"ROM 폴더\"를 열어" },
        ["note.no_roms3"] = new[] { "SEUS ARQUIVOS .SFC / .SMC", "YOUR .SFC / .SMC FILES", "自分の .SFC / .SMC を入れてください", "DEINE .SFC / .SMC DATEIEN", "VOS FICHIERS .SFC / .SMC", "您的 .SFC / .SMC 文件", "본인의 .SFC / .SMC 파일을 복사하세요" },
        ["note.esc"] = new[] { "ESC MINIMIZA O JOGO", "ESC MINIMIZES THE GAME", "ESCでゲームを最小化", "ESC MINIMIERT DAS SPIEL", "ECHAP REDUIT LE JEU", "按ESC最小化游戏", "ESC로 게임 최소화" },
        ["toast.esc"] = new[] { "Esc minimiza o jogo", "Esc minimizes the game", "Escでゲームを最小化", "Esc minimiert das Spiel", "Echap reduit le jeu", "按Esc最小化游戏", "Esc로 게임 최소화" },
        ["tv.back"] = new[] { "TV: atras do personagem", "TV: behind the character", "テレビ：キャラの後ろ", "TV: hinter der Figur", "TV : derriere le personnage", "电视：角色后方", "TV: 캐릭터 뒤" },
        ["tv.front"] = new[] { "TV: na frente do personagem", "TV: in front of the character", "テレビ：キャラの前", "TV: vor der Figur", "TV : devant le personnage", "电视：角色前方", "TV: 캐릭터 앞" },

        ["opt.title"] = new[] { "OPCOES", "OPTIONS", "設定", "OPTIONEN", "OPTIONS", "设置", "설정" },
        ["opt.core"] = new[] { "CORE SNES9X", "CORE SNES9X", "コア SNES9X", "CORE SNES9X", "CORE SNES9X", "核心 SNES9X", "코어 SNES9X" },
        ["opt.status"] = new[] { "STATUS", "STATUS", "状態", "STATUS", "STATUT", "状态", "상태" },
        ["opt.installed"] = new[] { "INSTALADO", "INSTALLED", "インストール済み", "INSTALLIERT", "INSTALLE", "已安装", "설치됨" },
        ["opt.not_installed"] = new[] { "NAO INSTALADO", "NOT INSTALLED", "未インストール", "NICHT INSTALLIERT", "NON INSTALLE", "未安装", "설치 안 됨" },
        ["opt.download"] = new[] { "BAIXAR CORE DO LIBRETRO", "DOWNLOAD LIBRETRO CORE", "LIBRETROコアをダウンロード", "LIBRETRO-CORE LADEN", "TELECHARGER LE CORE LIBRETRO", "下载 LIBRETRO 核心", "LIBRETRO 코어 다운로드" },
        ["opt.redownload"] = new[] { "BAIXAR NOVAMENTE", "DOWNLOAD AGAIN", "再ダウンロード", "ERNEUT LADEN", "TELECHARGER A NOUVEAU", "重新下载", "다시 다운로드" },
        ["opt.downloading"] = new[] { "BAIXANDO...", "DOWNLOADING...", "ダウンロード中...", "LAEDT...", "TELECHARGEMENT...", "下载中...", "다운로드 중..." },
        ["opt.audio_window"] = new[] { "AUDIO E JANELA", "AUDIO AND WINDOW", "音声と表示", "AUDIO UND ANZEIGE", "AUDIO ET AFFICHAGE", "音频与显示", "오디오 및 표시" },
        ["opt.volume"] = new[] { "VOLUME", "VOLUME", "音量", "LAUTSTAERKE", "VOLUME", "音量", "볼륨" },
        ["opt.opacity"] = new[] { "OPACIDADE", "OPACITY", "不透明度", "DECKKRAFT", "OPACITE", "不透明度", "불투명도" },
        ["opt.mute_unfocused"] = new[] { "SILENCIAR SEM FOCO", "MUTE WHEN UNFOCUSED", "非フォーカス時にミュート", "STUMM OHNE FOKUS", "MUET SANS FOCUS", "失去焦点时静音", "포커스 없으면 음소거" },
        ["opt.block_pad"] = new[] { "BLOQUEAR CONTROLE (AVISO DALAMUD)", "BLOCK GAMEPAD (DALAMUD NOTICE)", "ゲームパッドをブロック（Dalamud通知）", "GAMEPAD SPERREN (DALAMUD-HINWEIS)", "BLOQUER LA MANETTE (AVIS DALAMUD)", "屏蔽手柄（Dalamud提示）", "게임패드 차단 (Dalamud 알림)" },
        ["opt.int_scale"] = new[] { "ESCALA INTEIRA", "INTEGER SCALE", "整数倍スケール", "GANZZAHLIGE SKALIERUNG", "ECHELLE ENTIERE", "整数缩放", "정수 배율" },
        ["opt.tv_header"] = new[] { "TV NO JOGO", "TV IN THE GAME", "ゲーム内のテレビ", "TV IM SPIEL", "TV DANS LE JEU", "游戏内电视", "게임 속 TV" },
        ["opt.turn_side"] = new[] { "GIRAR TELA (LADO)", "TURN SCREEN (SIDE)", "画面を反転（位置）", "BILDSCHIRM DREHEN (SEITE)", "TOURNER L'ECRAN (COTE)", "换边（位置）", "화면 전환 (위치)" },
        ["opt.side_back"] = new[] { "ATRAS", "BEHIND", "後ろ", "HINTEN", "DERRIERE", "后方", "뒤" },
        ["opt.side_front"] = new[] { "FRENTE", "FRONT", "前", "VORNE", "DEVANT", "前方", "앞" },
        ["opt.mirror"] = new[] { "ESPELHAR IMAGEM", "MIRROR IMAGE", "画像を左右反転", "BILD SPIEGELN", "IMAGE EN MIROIR", "镜像图像", "이미지 좌우 반전" },
        ["opt.flip"] = new[] { "INVERTER IMAGEM (CIMA/BAIXO)", "FLIP IMAGE (UP/DOWN)", "画像を上下反転", "BILD KOPFUEBER", "INVERSER L'IMAGE (HAUT/BAS)", "上下翻转图像", "이미지 상하 반전" },
        ["opt.distance"] = new[] { "DISTANCIA", "DISTANCE", "距離", "ABSTAND", "DISTANCE", "距离", "거리" },
        ["opt.height"] = new[] { "ALTURA", "HEIGHT", "高さ", "HOEHE", "HAUTEUR", "高度", "높이" },
        ["opt.size"] = new[] { "TAMANHO", "SIZE", "サイズ", "GROESSE", "TAILLE", "大小", "크기" },
        ["opt.reset_tv"] = new[] { "REDEFINIR TV", "RESET TV", "テレビをリセット", "TV ZURUECKSETZEN", "REINITIALISER LA TV", "重置电视", "TV 초기화" },
        ["opt.keys_header"] = new[] { "TECLADO - CLIQUE E APERTE A TECLA", "KEYBOARD - CLICK AND PRESS A KEY", "キーボード - クリックしてキーを押す", "TASTATUR - KLICKEN, TASTE DRUECKEN", "CLAVIER - CLIQUEZ PUIS APPUYEZ", "键盘 - 点击后按键", "키보드 - 클릭 후 키 입력" },
        ["opt.press_key"] = new[] { "APERTE UMA TECLA...", "PRESS A KEY...", "キーを押してください...", "TASTE DRUECKEN...", "APPUYEZ SUR UNE TOUCHE...", "请按键...", "키를 누르세요..." },
        ["opt.none"] = new[] { "(NENHUMA)", "(NONE)", "(なし)", "(KEINE)", "(AUCUNE)", "(无)", "(없음)" },
        ["opt.restore_keys"] = new[] { "RESTAURAR TECLAS", "RESTORE KEYS", "キーを初期化", "TASTEN ZURUECKSETZEN", "RESTAURER LES TOUCHES", "恢复默认按键", "키 초기화" },
        ["opt.footer_note"] = new[] { "ESC MINIMIZA O JOGO. SO TECLADO.", "ESC MINIMIZES THE GAME. KEYBOARD ONLY.", "ESCで最小化。キーボードのみ。", "ESC MINIMIERT. NUR TASTATUR.", "ECHAP REDUIT LE JEU. CLAVIER SEUL.", "ESC最小化游戏。仅限键盘。", "ESC로 최소화. 키보드 전용." },
        ["opt.close"] = new[] { "FECHAR OPCOES", "CLOSE OPTIONS", "設定を閉じる", "OPTIONEN SCHLIESSEN", "FERMER LES OPTIONS", "关闭设置", "설정 닫기" },
        ["opt.language"] = new[] { "IDIOMA", "LANGUAGE", "言語", "SPRACHE", "LANGUE", "语言", "언어" },

        ["core.download_first"] = new[] { "Baixe o core antes de abrir uma ROM.", "Download the core before opening a ROM.", "ROMを開く前にコアをダウンロードしてください。", "Lade den Core, bevor du eine ROM oeffnest.", "Telechargez le core avant d'ouvrir une ROM.", "打开ROM前请先下载核心。", "ROM을 열기 전에 코어를 다운로드하세요." },
        ["core.downloading"] = new[] { "Baixando...", "Downloading...", "ダウンロード中...", "Lade herunter...", "Telechargement...", "下载中...", "다운로드 중..." },
        ["core.fail"] = new[] { "Falha no download", "Download failed", "ダウンロード失敗", "Download fehlgeschlagen", "Echec du telechargement", "下载失败", "다운로드 실패" },
        ["core.installed"] = new[] { "Core instalado.", "Core installed.", "コアをインストールしました。", "Core installiert.", "Core installe.", "核心已安装。", "코어가 설치되었습니다." },

        ["dialog.title"] = new[] { "Escolha uma ROM de SNES", "Choose an SNES ROM", "SNESのROMを選択", "SNES-ROM waehlen", "Choisissez une ROM SNES", "选择 SNES ROM", "SNES ROM 선택" },
        ["dialog.roms"] = new[] { "ROMs SNES", "SNES ROMs", "SNES ROM", "SNES-ROMs", "ROMs SNES", "SNES ROM", "SNES ROM" },
        ["dialog.all"] = new[] { "Todos", "All", "すべて", "Alle", "Tous", "全部", "모두" },

        ["msg.state_saved"] = new[] { "Estado salvo.", "State saved.", "ステートを保存しました。", "Status gespeichert.", "Etat sauvegarde.", "进度已保存。", "상태를 저장했습니다." },
        ["msg.state_save_fail"] = new[] { "Nao foi possivel salvar o estado.", "Could not save the state.", "ステートを保存できませんでした。", "Status konnte nicht gespeichert werden.", "Impossible de sauvegarder l'etat.", "无法保存进度。", "상태를 저장할 수 없습니다." },
        ["msg.state_save_err"] = new[] { "Erro ao salvar estado", "Error saving state", "ステート保存エラー", "Fehler beim Speichern", "Erreur de sauvegarde", "保存进度出错", "상태 저장 오류" },
        ["msg.state_none"] = new[] { "Nenhum estado salvo para esta ROM.", "No saved state for this ROM.", "このROMのステートはありません。", "Kein Status fuer diese ROM gespeichert.", "Aucun etat sauvegarde pour cette ROM.", "此ROM没有存档进度。", "이 ROM에 저장된 상태가 없습니다." },
        ["msg.state_loaded"] = new[] { "Estado carregado.", "State loaded.", "ステートをロードしました。", "Status geladen.", "Etat charge.", "进度已读取。", "상태를 불러왔습니다." },
        ["msg.state_refused"] = new[] { "O core recusou o estado salvo.", "The core rejected the saved state.", "コアがステートを拒否しました。", "Der Core hat den Status abgelehnt.", "Le core a refuse l'etat sauvegarde.", "核心拒绝了该进度。", "코어가 저장된 상태를 거부했습니다." },
        ["msg.state_load_err"] = new[] { "Erro ao carregar estado", "Error loading state", "ステートのロードエラー", "Fehler beim Laden", "Erreur de chargement", "读取进度出错", "상태 불러오기 오류" },

        ["cmd.help"] = new[]
        {
            "/snes  abre/minimiza o emulador.  /snes <caminho da rom>  abre uma ROM.  /snes pause  pausa/continua.",
            "/snes  opens/minimizes the emulator.  /snes <rom path>  opens a ROM.  /snes pause  pauses/resumes.",
            "/snes  エミュレーターを開く/最小化。  /snes <ROMのパス>  ROMを開く。  /snes pause  一時停止/再開。",
            "/snes  oeffnet/minimiert den Emulator.  /snes <ROM-Pfad>  oeffnet eine ROM.  /snes pause  Pause/Fortsetzen.",
            "/snes  ouvre/reduit l'emulateur.  /snes <chemin de la rom>  ouvre une ROM.  /snes pause  pause/reprise.",
            "/snes  打开/最小化模拟器。  /snes <ROM路径>  打开ROM。  /snes pause  暂停/继续。",
            "/snes  에뮬레이터 열기/최소화.  /snes <ROM 경로>  ROM 열기.  /snes pause  일시정지/재개.",
        },
    };
}
