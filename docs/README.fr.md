# Vela Player

[English](../README.md) · [简体中文](README.zh.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Español](README.es.md) · **Français** · [Deutsch](README.de.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

Lecteur multimédia pour Windows inspiré d'[IINA](https://github.com/iina/iina) : libmpv assure la lecture et l'interface est écrite en C# / Avalonia. Il n'utilise aucun code source d'IINA.

## Installation

Lancez `VelaSetup-<version>.exe`. Nécessite Windows 10 (2004) 64 bits ou une version ultérieure. Ni .NET ni les droits d'administrateur ne sont requis.

- S'installe par défaut dans `%LOCALAPPDATA%\Programs\Vela`. Les paramètres et l'historique se trouvent dans `%APPDATA%\Vela` ; ils sont conservés lors des mises à jour, et vous choisissez de les supprimer ou non à la désinstallation.
- **Lecteur par défaut** : le programme d'installation enregistre tous les formats audio et vidéo. Laissez « Faire de Vela le lecteur par défaut (ouvre les Paramètres) » coché sur la dernière page pour ouvrir la page Applications par défaut de Windows, puis choisissez « Définir par défaut » ou sélectionnez Vela pour chaque format. Windows ne permet pas à un programme de le faire à votre place. Vous pourrez y revenir depuis Paramètres → Général → Lecteur par défaut.
- **Miniatures vidéo** : après l'installation, l'Explorateur affiche une image de chaque vidéo au lieu d'une icône, en affichage Icônes moyennes ou plus grand. Vela décode lui-même les images, donc rmvb, flv et d'autres formats fonctionnent aussi. Si rien ne change, vérifiez que « Toujours afficher des icônes, jamais des miniatures » est décoché dans Options des dossiers → Affichage.
- **Mises à jour** : Vela consulte GitHub une fois par jour et vous laisse décider. Le programme d'installation téléchargé est vérifié par SHA-256 et n'est pas lancé en cas de différence. Désactivez cette fonction dans Paramètres → Général → Mises à jour, ou vérifiez à la main avec « Rechercher des mises à jour… » dans le menu.
- Installation silencieuse : `VelaSetup-<version>.exe /S`. Désinstallation silencieuse : `Uninstall.exe /S`.
- Pour lire les sites de vidéos, placez le `yt-dlp.exe` de [yt-dlp](https://github.com/yt-dlp/yt-dlp) dans le dossier du programme ou dans PATH.
- Un pilote graphique installé est nécessaire : libmpv dépend de son fichier `vulkan-1.dll`. S'il manque, Vela le signale au démarrage.
- Le programme n'est pas signé : SmartScreen peut afficher un avertissement au premier lancement.

## Fonctionnalités

| Catégorie | Détails |
|---|---|
| Ouverture | Fichiers, dossiers, URL, glisser-déposer, ligne de commande, fenêtre unique, lecteur par défaut |
| Lecture | Reprise, historique, chapitres, boucle A-B, répétition du fichier/de la liste, lecture aléatoire, image par image, vitesse de 0,25 à 4×, aller à un instant |
| Interface | Commandes flottantes déplaçables ou en bas, masquage automatique, miniatures sur la barre de lecture, image dans l'image, mode musique, toujours au premier plan, plein écran |
| Langues | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский ; celle du système par défaut |
| Vidéo | Décodage matériel, format d'image, recadrage, rotation, miroir, désentrelacement, luminosité/contraste/saturation/gamma/teinte, captures d'écran |
| Audio | Plusieurs pistes, pistes externes, périphérique de sortie, décalage, égaliseur 10 bandes avec préréglages |
| Sous-titres | Intégrés/externes, deux à la fois, décalage, position, style, encodage, recherche en ligne (OpenSubtitles, assrt ; avec votre propre clé API) |
| Avancé | Raccourcis personnalisés, filtres audio/vidéo, informations du média, journal, mpv.conf et scripts Lua/JS, commandes multimédias du système (SMTC) |

Absents par rapport à IINA : le système de plugins JavaScript, les extensions de navigateur, Touch Bar / Force Touch, le recadrage par sélection à la souris et la sortie HDR directe.

## Raccourcis courants

`Espace` lecture/pause · `←/→` 5 secondes · `↑/↓` volume · `F`/double-clic plein écran · `[`/`]` vitesse · `,`/`.` image par image · `Ctrl+L` boucle A-B · `Ctrl+S` capture d'écran · `Ctrl+P` liste de lecture · `Ctrl+E` réglages vidéo · `Ctrl+Shift+P` image dans l'image · `Ctrl+M` mode musique · `Ctrl+,` paramètres

Tous sont modifiables dans Paramètres → Raccourcis clavier. Une commande peut être une action du lecteur commençant par `@` ou n'importe quelle commande mpv.

## Ligne de commande

```
Vela.exe [fichier ou URL…] [--append] [--new-window] [--cmd=commande]
```

`--cmd` est envoyé à la fenêtre déjà ouverte, par exemple `Vela.exe "--cmd=cycle pause"`.

## Compilation et développement

Consultez les [instructions en anglais](../README.md#building).

## Licence

Vela est publié sous [GPL-3.0](../LICENSE). Le fichier `libmpv-2.dll` fourni provient de [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake) et est une version GPL ; sa redistribution doit elle aussi respecter la GPL, y compris la mise à disposition du code source. Les icônes proviennent de Material Icons (Apache-2.0).
