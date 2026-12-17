# Rapport – Tower Defense (PO3L, POO en C#)

**Auteur :** Noah Bertholet
**Technologies :** C# / .NET 10, Avalonia 12 (MVVM avec CommunityToolkit.Mvvm), xUnit

---

## 1. Introduction

Ce projet est un tower defense en temps réel développé pour le cours de programmation orientée objet. Des vagues d'ennemis partent d'un point d'apparition et suivent un chemin jusqu'à la base. Le joueur pose des tours sur les cases constructibles pour les arrêter avant que la base ne tombe.

La solution est découpée en trois projets :

| Projet | Rôle |
|---|---|
| `TowerDefense.Core` | Toute la logique du jeu : carte, ennemis, tours, vagues, économie, scores, godmode. **Aucune dépendance vers Avalonia.** |
| `TowerDefense.App` | L'interface Avalonia (MVVM). Les ViewModels lisent l'état de `Game` à chaque image et l'affichent. |
| `TowerDefense.Tests` | 65 tests xUnit sur la logique, lancés sans interface graphique. |

Cette séparation était le point de départ de toute la conception : `Game` ne sait pas qu'il est affiché. La vue ne fait qu'appeler `Game.Update(dt)` toutes les 16 ms (un `DispatcherTimer`), puis recopier l'état du modèle dans les ViewModels. Toute règle du jeu peut donc être testée avec un simple `new Game(...)`.

### Fonctionnalités réalisées

- **Carte lue depuis un fichier** (`maps/level1.txt`) : `S` apparition, `B` base, `#` chemin, `.` case constructible, `X` décor. Le chemin est reconstruit automatiquement par `MapLoader`.
- **Trois tours au comportement différent** : l'Archer tire sur une cible, le Frost ne fait pas de dégâts mais ralentit (50 % pendant 2,5 s), et le Mortier frappe une zone et laisse au sol un feu qui brûle 3 s.
- **Amélioration (3 niveaux) et revente** : +50 % de dégâts et +0,5 de portée par niveau, revente à 75 % de ce qui a été investi dans la tour.
- **Économie** : 100 pièces d'or au départ, une récompense par ennemi tué (selon son type) et un bonus de 20 or par vague terminée.
- **Quatre ennemis** : le Warrior (équilibré), l'Archer (rapide et fragile), le Tank (lent, résistant, ralenti deux fois moins) et le Drake (volant : il ignore le feu du Mortier et dépasse la file d'ennemis).
- **Vagues configurables** dans `maps/waves.txt` : 10 vagues, chacune avec ses groupes d'ennemis et un pourcentage de PV qui augmente.
- **Points de vie de la base** : chaque ennemi qui l'atteint la frappe selon les dégâts de son type. Victoire quand les 10 vagues sont repoussées, défaite quand la base tombe à 0 PV.
- **Trois stratégies de ciblage** que l'on change pendant la partie, tour par tour : *Premier* (le plus avancé), *Proche* et *Faible* (le moins de PV).
- **Meilleurs scores persistants** dans un fichier JSON (`%AppData%\TowerDefense\highscores.json`), avec un top 10.
- **Bouton Recommencer / Rejouer** pour relancer une partie sans fermer l'application.

### Un choix différent de la consigne : l'ennemi reste à la base

La consigne prévoit qu'un ennemi qui atteint la base disparaisse après avoir infligé ses dégâts. J'ai fait un autre choix : l'ennemi **s'arrête devant la base et la frappe à intervalles réguliers** (`Enemy.TryAttack`, selon son `AttackCooldown`) jusqu'à ce qu'on le tue. Les dégâts dépendent toujours de son type, comme demandé.

Je trouve ce comportement plus intéressant à jouer. Un ennemi qui passe n'est pas « perdu » : on peut encore le rattraper, et c'est le rôle du canon installé sur la base (une `Tower` comme les autres, posée sur la case de la base). À l'inverse, un Tank laissé en vie continue de taper, ce qui oblige à défendre jusqu'au bout. Un badge « ×n » affiche le nombre d'ennemis en train de frapper la base.

---

## 2. Fonctionnalité supplémentaire : le Godmode

Le joueur dispose d'un pouvoir : le **Godmode**.

1. Il clique sur le bouton *Godmode* : un cercle doré de 2,5 cases de rayon suit la souris sur la carte.
2. Il clique sur la carte pour poser la zone.
3. Pendant **8 secondes**, toutes les tours dans la zone font **2× plus de dégâts** et tirent **2× plus vite**. Elles sont mises en évidence à l'écran.
4. Le Godmode ne peut être utilisé **qu'une seule fois par partie**. Il faut donc choisir le bon moment (un Drake, une vague de Tanks…) et le bon endroit.

Côté code, `GodModeZone` (dans `Core/Powers`) connaît son centre, son rayon et le temps restant. Juste avant que les tours tirent, `Game.ApplyGodMode()` règle les multiplicateurs `DamageMultiplier` et `FireRateMultiplier` de chaque tour : 2 si elle est dans la zone, 1 sinon. Les tours ne savent pas qu'un godmode existe : elles utilisent simplement `EffectiveDamage` et `EffectiveCooldown`.

---

## 3. Diagramme de classes

Le diagramme montre les classes principales du `Core` et le lien avec l'interface. Les classes purement visuelles (`CellViewModel`, `EnemyViewModel`, etc.) ne sont pas détaillées.

```mermaid
classDiagram
    direction LR

    class Game {
        +Map Map
        +int BaseHealth
        +int Gold
        +GameState State
        +GodModeZone GodMode
        +Start()
        +Update(dt)
        +BuildTower(position, type) Tower
        +UpgradeTower(tower) bool
        +SellTower(tower) bool
        +ActivateGodMode(center) bool
        +CreateHighScore(name) HighScore
    }

    class Map {
        +int Rows
        +int Columns
        +GridPosition Spawn
        +GridPosition Base
        +Path
        +IsBuildable(position) bool
    }
    class MapLoader {
        <<static>>
        +FromFile(path) Map
        +FromLines(lines) Map
    }

    class Tower {
        +GridPosition Position
        +int Level
        +int EffectiveDamage
        +double Range
        +ITargetingStrategy Targeting
        +Update(dt, enemies) Enemy
        #Hit(target, enemies)
    }
    class FrostTower {
        #Hit(target, enemies)
    }
    class MortarTower {
        +Zones
        +Update(dt, enemies) Enemy
        #Hit(target, enemies)
    }
    class BurningZone {
        +Position Center
        +Update(dt, enemies)
    }
    class TowerType {
        <<record>>
        +string Name
        +int Damage
        +int Cost
        +Factory
        +Build(position) Tower
    }

    class ITargetingStrategy {
        <<interface>>
        +string Name
        +ChooseTarget(tower, candidates) Enemy
    }
    class FirstStrategy
    class NearestStrategy
    class WeakestStrategy

    class Enemy {
        +int Health
        +double Progress
        +bool IsAtBase
        +Update(dt, maxDistance)
        +TryAttack(dt) bool
        +TakeDamage(amount)
        +ApplySlow(factor, duration)
    }
    class EnemyType {
        <<record>>
        +string Name
        +double Speed
        +int Health
        +int Damage
        +bool IsFlying
        +double SlowResistance
    }

    class Wave {
        <<record>>
        +int HealthPercent
        +SpawnOrder()
    }
    class WaveGroup {
        <<record>>
        +EnemyType Type
        +int Count
    }
    class WaveLoader {
        <<static>>
        +FromFile(path)
    }

    class GodModeZone {
        +Position Center
        +double TimeLeft
        +Contains(tower) bool
    }

    class HighScore {
        <<record>>
        +CompareTo(other) int
    }
    class HighScoreTable {
        +Add(score) int
    }
    class IHighScoreRepository {
        <<interface>>
        +Load()
        +Save(scores)
    }
    class JsonHighScoreRepository

    class MainViewModel {
        -Game _game
        -OnTick()
    }

    Game "1" *-- "1" Map
    Game "1" *-- "*" Tower
    Game "1" *-- "*" Enemy
    Game "1" o-- "*" Wave
    Game "1" *-- "0..1" GodModeZone
    MapLoader ..> Map : crée
    WaveLoader ..> Wave : crée

    Tower <|-- FrostTower
    Tower <|-- MortarTower
    MortarTower "1" *-- "*" BurningZone
    Tower --> ITargetingStrategy
    Tower --> TowerType
    TowerType ..> Tower : fabrique

    ITargetingStrategy <|.. FirstStrategy
    ITargetingStrategy <|.. NearestStrategy
    ITargetingStrategy <|.. WeakestStrategy

    Enemy --> EnemyType
    Wave "1" *-- "*" WaveGroup
    WaveGroup --> EnemyType

    HighScoreTable --> IHighScoreRepository
    IHighScoreRepository <|.. JsonHighScoreRepository
    HighScoreTable o-- "*" HighScore

    MainViewModel --> Game
    MainViewModel --> HighScoreTable
```

---

## 4. Diagramme de séquence : une image de la boucle de jeu

Toutes les 16 ms, le `DispatcherTimer` déclenche `MainViewModel.OnTick`. La séquence ci-dessous montre ce qui se passe pendant une image où une tour tire sur un ennemi et le tue.

```mermaid
sequenceDiagram
    participant Timer as DispatcherTimer
    participant VM as MainViewModel
    participant G as Game
    participant E as Enemy
    participant T as Tower
    participant S as ITargetingStrategy

    Timer->>VM: Tick (toutes les 16 ms)
    VM->>G: Update(dt)
    G->>G: UpdateWaves(dt)
    Note right of G: fait apparaître le prochain ennemi<br/>ou lance la vague suivante
    G->>G: UpdateGodMode(dt)
    loop chaque ennemi, du plus avancé au moins avancé
        alt pas encore à la base
            G->>E: Update(dt, maxDistance)
        else devant la base
            G->>E: TryAttack(dt)
            E-->>G: true
            G->>G: BaseHealth -= Damage
        end
    end
    G->>G: ApplyGodMode()
    loop chaque tour
        G->>T: Update(dt, enemies)
        T->>S: ChooseTarget(tour, ennemis à portée)
        S-->>T: cible
        T->>E: Hit → TakeDamage(EffectiveDamage)
    end
    G->>G: RemoveDeadEnemies()
    Note right of G: Kills++, Gold += Reward
    G->>G: BaseHealth <= 0 ? State = Lost
    VM->>VM: SyncEnemies(), SyncBurningZones()
    VM->>VM: recopie Gold, BaseHealth, vague, godmode
    Note over VM: les bindings Avalonia<br/>mettent l'écran à jour
```

Le ViewModel n'a aucune règle de jeu : il appelle `Update`, puis il lit. C'est ce qui permet aux tests d'appeler `game.Update(1.0)` directement, sans fenêtre.

---

## 5. Diagramme d'activité : déroulement d'une partie

```mermaid
flowchart TD
    A([Lancement de l'application]) --> B[Charger level1.txt et waves.txt]
    B --> C[Créer la partie : 20 PV, 100 or, canon de la base]
    C --> D[Le joueur pose ses premières tours]
    D --> E{Lancer le jeu ?}
    E -- non --> D
    E -- oui --> F[Démarrer la vague n]
    F --> G[Faire apparaître un ennemi par seconde]
    G --> H[Les ennemis avancent, les tours tirent]
    H --> I{Base à 0 PV ?}
    I -- oui --> L([Défaite])
    I -- non --> J{Tous les ennemis de la vague sont morts ?}
    J -- non --> H
    J -- oui --> K[+20 or, vague gagnée]
    K --> M{Dernière vague ?}
    M -- oui --> V([Victoire])
    M -- non --> N[Pause de 15 s : construire, améliorer, vendre]
    N --> F
    L --> P[Entrer son nom et enregistrer le score]
    V --> P
    P --> Q[Afficher le top 10]
    Q --> R{Rejouer ?}
    R -- oui --> C
    R -- non --> Z([Fin])
```

Pendant toute la phase de jeu (de F à M), le joueur peut aussi à tout moment construire, améliorer ou vendre une tour, changer sa stratégie de ciblage, et poser son unique Godmode.

---

## 6. Design patterns

### 6.1 Strategy : le ciblage des tours

**Le problème.** La consigne demande plusieurs façons de choisir une cible (le plus avancé, le plus proche, le plus faible…), modifiables pendant la partie. La solution naïve serait un `switch` dans `Tower.Update` sur une valeur d'énumération. Chaque nouvelle façon de viser obligerait alors à modifier `Tower`, et la classe grossirait à chaque ajout.

**La solution.** Le choix de la cible est sorti de `Tower` et placé derrière une interface :

```csharp
public interface ITargetingStrategy
{
    string Name { get; }
    Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates);
}
```

Chaque stratégie est une petite classe d'une ligne :

```csharp
public class FirstStrategy : ITargetingStrategy
{
    public string Name => "Premier";
    public Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates) =>
        candidates.MaxBy(e => e.Progress);
}
```

La tour garde une référence `Targeting` qu'on peut remplacer à tout moment. Dans l'interface, c'est la `ComboBox` du panneau de la tour sélectionnée :

```csharp
var candidates = enemies.Where(e => !e.IsDead && IsInRange(e));
Enemy? target = Targeting.ChooseTarget(this, candidates);
```

**Ce que ça apporte.**
- `Tower` ne connaît aucune stratégie concrète. Ajouter « le plus de PV » ou « le plus rapide » revient à écrire une nouvelle classe, sans modifier `Tower`.
- Chaque stratégie se teste seule (`TargetingTest.cs`).
- Les stratégies n'ont pas d'état : une seule instance de chacune est partagée par toutes les tours (`TargetingStrategies.All`).

### 6.2 Factory : la fabrication des tours

**Le problème.** Les tours n'ont pas toutes la même classe : `Tower` pour l'Archer, `FrostTower` et `MortarTower` pour les autres. Au départ, `Game.BuildTower` choisissait la classe avec une condition sur le type (`type == Frost ? new FrostTower(...) : ...`). Chaque nouvelle tour obligeait donc à modifier `Game`, qui n'a pourtant rien à voir avec le comportement d'une tour.

**La solution.** Chaque `TowerType` porte sa propre fabrique, une fonction qui crée la bonne sous-classe :

```csharp
public record TowerType(string Name, int Damage, double Range, double Cooldown, int Cost,
                        Func<GridPosition, TowerType, Tower>? Factory = null,
                        string Color = "Gray")
{
    public static readonly TowerType Frost = new("Frost", Damage: 0, Range: 2.5, Cooldown: 0.8, Cost: 60,
        Factory: (position, type) => new FrostTower(position, type), Color: "DeepSkyBlue");

    public Tower Build(GridPosition position)
    {
        if (Factory is null)
            return new Tower(position, this);   // tour « normale »
        return Factory(position, this);
    }
}
```

`Game` ne fait plus que demander la tour au type :

```csharp
Tower tower = type.Build(position);
```

**Ce que ça apporte.** `Game` ne connaît plus `FrostTower` ni `MortarTower`. Le type qui décrit une tour (prix, dégâts, couleur) est aussi celui qui sait la construire : toute l'information sur une tour est au même endroit.

### 6.3 Autres patterns présents

- **Héritage et méthode template** : `Tower.Update` contient tout l'algorithme de tir (recharge, recherche de cible, remise à zéro du compteur). Seule l'étape « que se passe-t-il quand on touche » est la méthode virtuelle `Hit`, redéfinie par `FrostTower` (ralentir) et `MortarTower` (zone de dégâts puis feu au sol).
- **Repository** : `IHighScoreRepository` cache la façon dont les scores sont stockés (voir la section SOLID).
- **MVVM / Observer** : les ViewModels exposent des propriétés observables (`[ObservableProperty]`) et des `ObservableCollection`, et Avalonia se met à jour automatiquement par les bindings.

---

## 7. Principes SOLID

### 7.1 O – Ouvert/fermé (Open/Closed)

*Une classe doit être ouverte à l'extension mais fermée à la modification.*

Plusieurs endroits du projet ont été réécrits pour respecter ce principe :

- **Tours** : grâce à la Factory, ajouter une tour ne modifie ni `Game` ni `Tower`. On ajoute une sous-classe et une entrée dans le catalogue `TowerType` (voir la section 8).
- **Ennemis** : un type d'ennemi est une simple donnée (`EnemyType`). Sa résistance, le fait qu'il vole et même son **apparence** (`Color`, `DisplaySize`) sont dans le type. Au départ, `EnemyViewModel` contenait un `switch` sur le nom de l'ennemi pour choisir sa couleur. Il a été supprimé : la vue lit maintenant `type.Color`. Ajouter un ennemi ne touche donc plus à l'interface.
- **Vagues** : `WaveLoader` trouve les ennemis par leur nom dans `EnemyType.All`. Un nouvel ennemi est utilisable dans `waves.txt` sans modifier le chargeur.
- **Ciblage** : une nouvelle stratégie est une nouvelle classe (Strategy).

### 7.2 D – Inversion des dépendances (Dependency Inversion)

*Les modules de haut niveau ne doivent pas dépendre des détails, mais d'abstractions.*

Le tableau des scores (`HighScoreTable`) doit charger et sauvegarder des scores, mais il n'a pas à savoir que c'est un fichier JSON. Il dépend d'une interface :

```csharp
public interface IHighScoreRepository
{
    IReadOnlyList<HighScore> Load();
    void Save(IReadOnlyList<HighScore> scores);
}

public class HighScoreTable
{
    private readonly IHighScoreRepository _repository;
    public HighScoreTable(IHighScoreRepository repository) { ... }
}
```

La seule implémentation du jeu est `JsonHighScoreRepository`, choisie à un seul endroit, dans `MainViewModel` :

```csharp
new HighScoreTable(new JsonHighScoreRepository(JsonHighScoreRepository.DefaultPath));
```

**Ce que ça apporte.**
- Dans les tests (`HighScoreTest.cs`), le classement est vérifié avec un faux dépôt en mémoire (`MemoryRepository`), sans passer par un fichier. Le dépôt JSON a son propre test, séparé.
- Passer à une base de données ou à un serveur en ligne ne demanderait qu'une nouvelle classe qui implémente `IHighScoreRepository`, sans toucher au classement.

### 7.3 S – Responsabilité unique (Single Responsibility)

Chaque classe a une seule raison de changer :

- `MapLoader` lit une carte, `WaveLoader` lit des vagues ; ni l'un ni l'autre ne joue.
- `HighScore` sait se comparer (`IComparable<HighScore>`), `HighScoreTable` garde le top 10, et le dépôt s'occupe du stockage.
- `GodModeZone` gère le temps et le rayon de la zone ; `Game` décide quelles tours sont boostées.
- Le `Core` contient toutes les règles et l'`App` se contente de les afficher.

---

## 8. Démonstration d'extensibilité

### 8.1 Ajouter un ennemi : le « Gobelin »

Un gobelin rapide, fragile, qui rapporte peu. **Une seule ligne** est ajoutée, dans `EnemyType.cs` :

```csharp
public static readonly EnemyType Goblin = new("Goblin", Speed: 2.0, Health: 25, Damage: 1, AttackCooldown: 0.5, Reward: 4,
    Color: "Olive", DisplaySize: 0.4);

public static readonly IReadOnlyList<EnemyType> All = new[] { Archer, Warrior, Tank, Drake, Goblin };
```

Il peut aussitôt être utilisé dans `maps/waves.txt` :

```
120  Warrior:6 Goblin:10
```

Rien d'autre ne change : ni `Game`, ni `Enemy`, ni `WaveLoader`, ni les ViewModels. La couleur et la taille viennent du type.

### 8.2 Ajouter une tour : la tour « Poison »

Une tour qui ne fait pas de gros dégâts mais ralentit légèrement **et** blesse. On ajoute une nouvelle classe :

```csharp
public class PoisonTower : Tower
{
    public PoisonTower(GridPosition position, TowerType type) : base(position, type) { }

    protected override void Hit(Enemy target, IEnumerable<Enemy> enemies)
    {
        target.TakeDamage(EffectiveDamage);
        target.ApplySlow(0.8, 1.0);   // 80 % de la vitesse pendant 1 s
    }
}
```

Puis on l'inscrit dans le catalogue `TowerType` avec sa fabrique :

```csharp
public static readonly TowerType Poison = new("Poison", Damage: 4, Range: 2.0, Cooldown: 0.6, Cost: 70,
    Factory: (position, type) => new PoisonTower(position, type), Color: "YellowGreen");

public static readonly IReadOnlyList<TowerType> All = new[] { Archer, Frost, Mortier, Poison };
```

Elle apparaît dans le magasin, se construit, s'améliore, se vend, change de stratégie et profite du Godmode **sans aucune modification** de `Game`, de `Tower` ni de l'interface. Tout ce code passe par la classe de base `Tower` et par `TowerType.Build`.

### 8.3 Ajouter une stratégie ou une carte

- **Stratégie** : une classe qui implémente `ITargetingStrategy` (par exemple « le plus de PV » avec `candidates.MaxBy(e => e.Health)`), ajoutée à `TargetingStrategies.All`. Elle apparaît dans la liste déroulante.
- **Carte** : un nouveau fichier texte avec les symboles `S`, `B`, `#`, `.` et `X`. `MapLoader` reconstruit le chemin tout seul.

### 8.4 La limite actuelle

Les listes `EnemyType.All` et `TowerType.All` sont écrites dans le code : ajouter un type demande donc d'ajouter une ligne dans ce catalogue. C'est le seul point à toucher, et il ne contient aucune logique. Pour aller plus loin, on pourrait charger les caractéristiques des ennemis depuis un fichier, comme les vagues.

---

## 9. Tests

La logique est couverte par **65 tests xUnit**, répartis en 13 fichiers. Ils créent une partie, appellent `Update` avec un temps donné et vérifient l'état :

| Fichier | Ce qui est testé |
|---|---|
| `MapLoaderTest` | lecture de la carte, chemin, erreurs de format |
| `EnemyTest` | déplacement, attaque de la base, mort |
| `TowerTest` | portée, recharge, choix de cible, canon de la base |
| `SpecialTowerTest` | ralentissement du Frost, feu du Mortier |
| `TargetingTest` | les trois stratégies |
| `EconomyTest`, `UpgradeSellTest` | or, achat, amélioration, revente |
| `WaveTest`, `WaveLoaderTest`, `QueueTest` | vagues, fichier de vagues, file d'attente |
| `ResistanceTest` | volants et résistance au ralentissement |
| `HighScoreTest` | classement et sauvegarde (faux dépôt) |
| `GodModeTest` | zone, durée, une seule utilisation par partie |

L'équilibrage (PV des ennemis, pourcentages des vagues) a été réglé à l'aide d'une petite simulation : un joueur « raisonnable » gagne de justesse, et un joueur qui ne pose que des Archers perd vers la vague 5.

---

## 10. Conclusion

Le jeu remplit toutes les fonctionnalités demandées et ajoute un pouvoir de Godmode, à poser au bon moment et au bon endroit. Le point dont je suis le plus satisfait est la séparation entre le `Core` et l'interface : toutes les règles sont testables sans Avalonia, et l'interface ne fait qu'afficher le modèle.

Le projet m'a aussi montré à quoi servent concrètement les principes vus au cours. Plusieurs parties ont d'abord été écrites « simplement » (un `switch` sur le nom de l'ennemi pour la couleur, une condition dans `BuildTower` pour choisir la classe de tour), puis réécrites quand il a fallu ajouter des types. C'est à ce moment-là que la Factory et l'ouvert/fermé ont pris leur sens.

**Pistes d'amélioration :**
- charger les types d'ennemis et de tours depuis un fichier, comme les vagues, pour supprimer complètement les catalogues écrits dans le code ;
- proposer plusieurs cartes et un choix de niveau ;
- ajouter d'autres pouvoirs pour le joueur, sur le modèle de `GodModeZone`.
