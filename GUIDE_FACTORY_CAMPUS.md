# Factory Campus — démarrer et présenter le projet

## Ouvrir le bon projet
Projet : `C:/Users/salah/Desktop/UnityUpgrade`.
Version : Unity 6000.6.2f1. Ajouter ce dossier à Unity Hub.
Scène principale : `Assets/Scenes/FactoryCampus.unity`.
La scène est construite et enregistrée ; elle figure en premier dans les scènes de build.
Ne pas ouvrir le sous-dossier ancien `Membre2_Equipements_Securite` comme projet.

## Déroulement
1. Choisir Formation guidée ou Évaluation autonome, puis une mission.
2. Lire l'ordre au bureau de l'accueil.
3. Aller au vestiaire, interagir avec le casier, choisir une tenue adaptée et regarder l'habillage animé. Le questionnaire est facultatif : ouvrir sa borne à l'accueil pour le consulter.
4. Rejoindre l'atelier, recueillir trois indices : historique, observation, plaque des énergies.
5. Conclure le diagnostic et sélectionner les dangers réellement justifiés.
6. Effectuer l'arrêt et la mise en sécurité simulée. Les sources diffèrent selon le cas.
7. Choisir les outils et la pièce au magasin ; poser le balisage et valider le permis d'intervention.
8. Ouvrir le protecteur, déposer, remplacer, choisir le réglage de la fiche, refermer et contrôler.
9. Retourner à l'accueil, rédiger une observation puis choisir l'état final du compte rendu.
10. Consulter le bilan ; exporter le rapport, rejouer sans guide ou passer à un autre cas.

Toutes les missions sont accessibles pour la démonstration. Ordre pédagogique conseillé : C-07, P-12, H-04, puis évaluation. La tenue validée est conservée pendant cette session. Les meilleurs scores par cas sont sauvegardés localement.

## Espaces
- Accueil : ordres, comptes rendus et consignes.
- Vestiaire : casiers et préparation du travailleur, accessible physiquement après lecture de l'ordre.
- Galerie centrale : circulation et accès aux ateliers.
- Atelier A : convoyeur C-07.
- Atelier B : poussoir pneumatique P-12.
- Magasin : cadenas, contrôleur, clé et pièces de remplacement, y compris une pièce distractrice.
- Atelier C : presse H-04.

Les ateliers et le magasin sont accessibles par les ouvertures de la galerie. Le plan M indique votre position. Les personnages d’ambiance ont été retirés. Le seul corps est celui du joueur, visible dans le miroir du vestiaire. Le NavMesh reste disponible pour vérifier l’accès aux postes.

## Commandes
| Commande | Rôle |
|---|---|
| ZQSD / WASD / flèches | Marcher |
| Maj | Marcher plus vite |
| Clic dans le jeu + souris | Regarder |
| Clic droit maintenu | Regarder avec souris libre |
| E | Interagir à proximité, sans viser un petit collider |
| F | Changer d'objet sélectionné quand plusieurs postes sont proches |
| G | Ranger l'objet tenu |
| Tab | Carnet : indices, progression et historique des décisions |
| M | Plan du campus |
| H | Demander un indice, avec pénalité de score |
| Échap | Fermer une fenêtre ou libérer la souris |
| F10 | Retour au choix des missions |

En mode guidé, la prochaine destination ou l'outil requis est indiqué. En évaluation, aucun repère de réponse ; les postes proches restent nommés pour que l'interface demeure utilisable. Le plan montre toujours les salles et votre position.

## Les trois cas — aide pour préparer la démonstration
| Cas | Indices déterminants | Risques du modèle | Pièce |
|---|---|---|---|
| C-07 | Colis en mouvement mais compteur à zéro ; lentille fissurée et entrée inactive | Électricité, entraînement | Capteur optique |
| P-12 | Course incomplète, raccord fissuré, fuite simulée et pression anormale | Électricité, mouvement, pression | Raccord pneumatique |
| H-04 | Alarme de position haute, détecteur endommagé, absence de signal au repère | Électricité, mouvement, pression et gravité | Détecteur de position |

La presse exige une retenue mécanique simulée. Choisir un moteur au lieu de la pièce diagnostiquée ne valide pas le montage. Un simple arrêt n'autorise pas l'ouverture. Le contrôle final reste statique et hors énergie ; aucune remise en service réelle n'est enseignée.

## Ce qui réagit visiblement
- Les organes mobiles s'arrêtent après l'arrêt du cas actif.
- Les voyants changent d'état pendant la sécurisation.
- Les cadenas apparaissent lorsqu'ils sont posés ; ils quittent la main.
- Le manomètre passe à l'état déchargé dans la simulation après traitement des énergies résiduelles.
- La retenue de presse et le balisage apparaissent aux étapes correspondantes.
- Le protecteur pivote ; la pièce défectueuse disparaît puis une pièce neuve apparaît.
- Une décision dangereuse est bloquée, signalée et conservée dans le bilan.

## Fichiers et architecture
`Assets/FactoryCampus/Core/CampusModel.cs` : définitions des trois cas et logique métier pure C#. Les prérequis sont contrôlés avant chaque changement d'état.

`Assets/FactoryCampus/Runtime/CampusSession.cs` : choix de mission, interfaces, journal, décisions, score, sauvegarde locale et export des rapports.

`CampusPlayer.cs` : New Input System, déplacement CharacterController, interaction de proximité, objet tenu.

`CampusStation.cs` : lien entre un poste de la scène et une action, un outil ou une information.

`CampusMachineRig.cs` : réactions visuelles de la machine à l'état de la mission.

`CampusNavigation.cs` et `CampusPatrol.cs` : chargement du NavMesh et déplacement du technicien par NavMeshAgent.

`Assets/FactoryCampus/Editor/CampusBuilder.cs` : génération du décor, machines, commandes, matériaux et navigation ; vérification des références et des chemins vers les postes.

`CampusSmoke.cs` : vérification technique en Play mode. Ce test n'écrit pas dans le profil du joueur.

`Assets/FactorySafety` : tutoriel d'origine, contrôle de tenue, questions de sécurité et aperçu 3D du travailleur, réutilisés par le campus.

`Assets/Scenes/FactorySafety.unity` : tutoriel classique, accessible depuis le menu du campus. F10 permet d'en revenir.

`Assets/FactoryCampus/Generated` : matériaux, maillage biseauté et NavMesh générés. Ne pas confondre avec `Library`, qui est un cache régénérable.

## Scores et rapports
Score machine : 100, moins 5 par erreur, 5 supplémentaires par décision critique et 3 par indice. Une répétition d'une étape déjà validée n'ajoute pas d'erreur. Les réponses de prévention corrigées sont consignées séparément.

Le rapport contient la mission, le mode, les erreurs, les indices, le temps, la note rédigée et l'historique des décisions. L'emplacement exact s'affiche après EXPORTER LE RAPPORT. Les fichiers sont locaux, sous `Application.persistentDataPath/Reports`. Aucun envoi externe.

## Présentation au professeur
« Le tutoriel initial a évolué vers un campus de formation. L'apprenant prépare sa tenue, collecte des indices, formule un diagnostic et justifie les risques. Il doit ensuite choisir les outils et suivre les prérequis de mise en sécurité avant de réparer. Trois cas changent les indices, la pièce et les énergies. Un mode autonome retire le repère donnant la prochaine destination. Le bilan garde une trace des décisions. »

À montrer : tenter une ouverture prématurée, choisir une mauvaise pièce puis corriger, montrer le carnet, comparer le cas électrique et la presse, puis exporter un compte rendu.

## Limites pédagogiques
Maquette fictive de sensibilisation, pas procédure d'intervention applicable à une machine réelle. Les EPI, moyens de séparation, vérifications, autorisations et modes opératoires réels doivent venir de l'évaluation des risques du site et des instructions du fabricant. Les interactions de contrôle sont abstraites ; aucun geste technique électrique/hydraulique réel n'est détaillé.

Référence de prévention : INRS, Utilisation des machines / Prévention des risques liés à l'utilisation des machines : https://www.inrs.fr/risques/utilisation-machines/prevention-risques-utilisation-machines

## Maintenance du projet
Ouvrir d'abord la scène FactoryCampus. Menu `Factory Campus > Verifier les references de la scene` pour les contrôles. `Construire le campus complet` reconstruit la scène générée et remplace ses modifications manuelles : enregistrer ailleurs une scène personnalisée avant de le lancer.

Le cache Library copié était corrompu. Il a été préservé dans le dossier de travail Codex `work/UnityUpgrade-copied-Library`, puis régénéré. Les sources antérieures de FactorySafety ont été sauvegardées dans `work/UnityUpgrade-before`.

## Signaletique
Panneaux anthracite encadres, lignes et fleches directionnelles. Police Barlow Condensed SemiBold (Jeremy Tribby), licence OFL incluse dans Assets/FactoryCampus/Art/Fonts. Approximation du style de la photo, sans identification certaine de sa police.

## Mon vestiaire et le miroir
Après lecture de l’ordre, aller au vestiaire à droite de l’accueil. Appuyer sur E près du casier personnel, choisir les cinq protections adaptées et valider. Le joueur se place devant le miroir plein pied : animation de 14 secondes avec chaussures, veste, lunettes de sécurité et casque jaune. Les mains et les équipements sont animés en première personne ; le miroir montre le corps entier dans le même temps. Après l’animation, les déplacements reprennent et l’équipement reste visible dans le reflet. Revenir au casier et appuyer sur E permet de revoir l’habillage. Le questionnaire reste facultatif à la borne de l’accueil.

Le corps du joueur utilise la couche 30, masquée à sa caméra principale, visible dans la réflexion. Les mains utilisent la couche 31, exclue du reflet. Le miroir utilise la couche 29 pour éviter une réflexion récursive. La caméra de réflexion n’est calculée qu’à moins de 12 mètres du miroir. Ces couches sont réservées par ce système.
