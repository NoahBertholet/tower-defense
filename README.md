# Tower Defense

Tower defense en temps réel réalisé en C# avec **Avalonia** (MVVM) pour le cours de programmation orientée objet (PO3L).

Des vagues d'ennemis suivent un chemin jusqu'à la base. Le joueur pose, améliore et revend des tours pour les arrêter avant que la base ne tombe.

Le rapport du projet (diagrammes, design patterns, SOLID, extensibilité) se trouve dans [RAPPORT.md](RAPPORT.md).

## Prérequis

- [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows, macOS ou Linux (Avalonia est multiplateforme)

Vérifier l'installation :

```bash
dotnet --version
```

## Lancer le jeu

Depuis la racine du dépôt :

```bash
dotnet run --project src/TowerDefense.App
```

Les paquets NuGet sont téléchargés automatiquement au premier lancement.

## Lancer les tests

```bash
dotnet test TowerDefense.slnx
```

> Si `dotnet build` ou `dotnet test` signale qu'il y a plusieurs fichiers de solution dans le dossier, il faut préciser `TowerDefense.slnx` comme ci-dessus.

## Comment jouer

1. **Choisir une tour** dans la liste « Tours à bâtir », à droite.
2. **Cliquer sur une case grise** (bordure dorée) pour la construire, si tu as assez d'or.
3. Cliquer sur **« Lancer le jeu »** : les vagues commencent. Entre deux vagues, une pause de 15 s permet de construire.
4. **Cliquer sur une tour posée** pour ouvrir son panneau :
   - changer sa **cible** : *Premier* (le plus avancé), *Proche* ou *Faible* (le moins de PV) ;
   - l'**améliorer** (3 niveaux) ;
   - la **vendre** (75 % de ce qu'elle a coûté).
5. **Godmode** (une fois par partie) : cliquer sur le bouton doré, puis sur la carte. Pendant 8 s, les tours dans le cercle font 2× plus de dégâts et tirent 2× plus vite.
6. **Victoire** quand les 10 vagues sont repoussées, **défaite** quand la base tombe à 0 PV. On peut alors enregistrer son score (top 10) et cliquer sur **« Rejouer »**. Le bouton **« Recommencer »** relance une partie à tout moment.

### Les tours

| Tour | Coût | Effet |
|---|---|---|
| Archer | 50 | Tire sur une seule cible |
| Frost | 60 | Pas de dégâts, ralentit l'ennemi de 50 % pendant 2,5 s |
| Mortier | 100 | Dégâts de zone, puis laisse un feu au sol pendant 3 s |

La base possède aussi un **canon** qui frappe les ennemis arrivés devant elle.

### Les ennemis

| Ennemi | Particularité |
|---|---|
| Warrior | Équilibré |
| Archer | Rapide et fragile |
| Tank | Lent, beaucoup de PV, ralenti deux fois moins |
| Drake | Volant : ignore le feu au sol et dépasse la file d'ennemis |

Un ennemi qui atteint la base ne disparaît pas : il reste devant et la frappe jusqu'à ce qu'on le tue.

## Personnaliser

- **Carte** : `src/TowerDefense.App/maps/level1.txt`
  `S` apparition, `B` base, `#` chemin, `.` case constructible, `X` décor.
- **Vagues** : `src/TowerDefense.App/maps/waves.txt`
  Une ligne par vague : `PV%  Nom:nombre ...`, par exemple `180  Warrior:10 Archer:4 Tank:1`. Les lignes qui commencent par `#` sont des commentaires.
- **Scores** : enregistrés dans `%AppData%\TowerDefense\highscores.json` (sous Linux/macOS : `~/.config/TowerDefense/highscores.json`).

## Structure du projet

```
TowerDefense.slnx
├── src/
│   ├── TowerDefense.Core/    logique du jeu, sans dépendance à Avalonia
│   │   ├── Enemies/          Enemy, EnemyType
│   │   ├── maps/             Map, MapLoader
│   │   ├── Powers/           GodModeZone
│   │   ├── Scores/           HighScore, HighScoreTable, dépôt JSON
│   │   ├── Towers/           Tower, FrostTower, MortarTower, TowerType, Targeting/
│   │   ├── Waves/            Wave, WaveLoader
│   │   └── Game.cs           la partie : boucle, économie, vagues, victoire/défaite
│   └── TowerDefense.App/     interface Avalonia (Views + ViewModels)
└── tests/
    └── TowerDefense.Tests/   65 tests xUnit sur la logique
```

## Auteur

Noah Bertholet – ECAM, cours PO3L (Quentin Lurkin), 2026.
