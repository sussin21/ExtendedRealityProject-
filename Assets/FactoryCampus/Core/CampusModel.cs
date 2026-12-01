using System;
using System.Collections.Generic;

namespace FactorySafety.Campus
{
    [Flags] public enum Hazard { None=0, Electrical=1, Movement=2, Pressure=4, Gravity=8, Chemicals=16 }
    public enum Equipment { None, Padlock, Tester, Spanner, Sensor, Coupling, LimitSwitch, Motor }
    public enum TaskAction {
        Job, Clue0, Clue1, Clue2, Diagnose, Hazards, Stop, IsolateElectrical, IsolateFluid,
        LockElectrical, LockFluid, Restrain, Release, Verify, Cordon, Permit, Open,
        Remove, Fit, Adjust, Close, Check, Report
    }
    public sealed class CaseDefinition
    {
        public int Id, Diagnosis, Adjustment;
        public string Code, Name, Room, Job, Repair, Fluid;
        public bool HasFluid, HasGravity;
        public Equipment Part;
        public Hazard Risks;
        public string[] Clues, Faults, Settings;
        public static CaseDefinition Get(int id)
        {
            switch(id)
            {
                case 1: return new CaseDefinition {
                    Id=1,Code="P-12",Name="Fuite pneumatique",Room="Atelier B / Pneumatique",
                    Job="Le poussoir pneumatique n'atteint plus sa position. Examiner les indices sans entrer dans la zone mobile. Remplacer uniquement la piece confirmee par le diagnostic.",
                    Repair="Remplacer le raccord de formation",Fluid="AIR",HasFluid=true,
                    Part=Equipment.Coupling,Risks=Hazard.Electrical|Hazard.Movement|Hazard.Pressure,
                    Clues=new[]{"HISTORIQUE : course incomplete depuis le dernier changement de tuyau ; moteur electrique sans defaut.","OBSERVATION : raccord rouge fissure, bruit de fuite simule ; pression affichee 3 bar au lieu de la reference du modele 6 bar.","PLAQUE P-12 : alimentation electrique et air comprime ; une pression residuelle reste possible apres un simple arret."},
                    Faults=new[]{"Capteur optique absent","Fuite au raccord pneumatique","Moteur electrique grille"},Diagnosis=1,
                    Settings=new[]{"Depasser la pression de reference","Verifier le raccord et la valeur de reference de la fiche","Laisser le raccord desserre"},Adjustment=1
                };
                case 2: return new CaseDefinition {
                    Id=2,Code="H-04",Name="Position incoherente",Room="Atelier C / Presse",
                    Job="La presse didactique signale une position haute incoherente. Identifier le defaut et les risques lies au coulisseau avant toute ouverture.",
                    Repair="Remplacer le detecteur de position",Fluid="HYDRAULIQUE",HasFluid=true,HasGravity=true,
                    Part=Equipment.LimitSwitch,Risks=Hazard.Electrical|Hazard.Movement|Hazard.Pressure|Hazard.Gravity,
                    Clues=new[]{"HISTORIQUE : alarme position haute intermittente. Pas d'alarme moteur ni de fuite observee.","OBSERVATION : detecteur de fin de course endommage ; le signal reste inactif au repere haut du modele.","PLAQUE H-04 : electricite + circuit hydraulique + coulisseau soumis a la gravite. Une retenue mecanique simulee est requise."},
                    Faults=new[]{"Detecteur de position defectueux","Colis bloque dans le convoyeur","Fuite du reseau d'air"},Diagnosis=0,
                    Settings=new[]{"Supprimer le detecteur du programme","Augmenter la vitesse de la presse","Aligner le detecteur sur le repere de la fiche"},Adjustment=2
                };
                default: return new CaseDefinition {
                    Id=0,Code="C-07",Name="Detection de colis",Room="Atelier A / Convoyeur",
                    Job="Les colis avancent mais ne sont plus comptes. Rechercher la cause a partir de trois indices, securiser l'intervention puis remplacer la piece confirmee.",
                    Repair="Remplacer le capteur photoelectrique",Fluid="",Part=Equipment.Sensor,
                    Risks=Hazard.Electrical|Hazard.Movement,
                    Clues=new[]{"HISTORIQUE : moteur et rouleaux fonctionnent ; compteur bloque a zero malgre le passage des colis.","OBSERVATION : lentille du capteur fissuree. Aucun colis coince ; entree automate du capteur reste inactive.","PLAQUE C-07 : une alimentation electrique ; risque d'entrainement entre les rouleaux. Aucun circuit sous pression sur ce modele."},
                    Faults=new[]{"Moteur grille","Capteur photoelectrique defectueux","Raccord d'air fissure"},Diagnosis=1,
                    Settings=new[]{"Desactiver la detection","Viser le plafond","Aligner le capteur sur le reflecteur de la fiche"},Adjustment=2
                };
            }
        }
    }
    // Fictional training state machine. No real electrical or hydraulic work instructions.
    public sealed class CampusMission
    {
        public readonly CaseDefinition Case;
        public readonly bool Guided;
        readonly HashSet<TaskAction> done=new HashSet<TaskAction>();
        public readonly List<string> Audit=new List<string>();
        public int Errors {get;private set;}
        public int Hints {get;private set;}
        public int CriticalErrors {get;private set;}
        public int Actions {get;private set;}
        public string Feedback {get;private set;}="Lisez l'ordre de travail a l'accueil.";
        public bool Complete=>Done(TaskAction.Report);
        public bool Stopped=>Done(TaskAction.Stop);
        public bool GuardOpen=>Done(TaskAction.Open)&&!Done(TaskAction.Close);
        public bool Safe=>Done(TaskAction.Verify)&&Done(TaskAction.Cordon)&&Done(TaskAction.Permit);
        public int Score=>Math.Max(0,100-Errors*5-CriticalErrors*5-Hints*3);
        public CampusMission(int id,bool guided) {Case=CaseDefinition.Get(id);Guided=guided;}
        public bool Done(TaskAction action)=>done.Contains(action);
        public List<TaskAction> Tasks()
        {
            var list=new List<TaskAction>{TaskAction.Job,TaskAction.Clue0,TaskAction.Clue1,TaskAction.Clue2,TaskAction.Diagnose,TaskAction.Hazards,TaskAction.Stop,TaskAction.IsolateElectrical};
            if(Case.HasFluid) list.Add(TaskAction.IsolateFluid);
            list.Add(TaskAction.LockElectrical);if(Case.HasFluid)list.Add(TaskAction.LockFluid);
            if(Case.HasGravity)list.Add(TaskAction.Restrain);
            list.AddRange(new[]{TaskAction.Release,TaskAction.Verify,TaskAction.Cordon,TaskAction.Permit,TaskAction.Open,TaskAction.Remove,TaskAction.Fit,TaskAction.Adjust,TaskAction.Close,TaskAction.Check,TaskAction.Report});
            return list;
        }
        public TaskAction Next() {foreach(var task in Tasks())if(!Done(task))return task;return TaskAction.Report;}
        public int CompletedCount {get {int n=0;foreach(var task in Tasks())if(Done(task))n++;return n;}}
        bool Deny(string message,bool critical=false)
        {
            Errors++;if(critical)CriticalErrors++;
            Feedback=(critical?"DANGER EVITE : ":"A REVOIR : ")+message;
            Audit.Add("REFUS | "+Feedback);return false;
        }
        public string Hint()
        {
            Hints++;Feedback="Indice : "+Title(Next())+". Consultez le carnet [Tab] et le plan [M].";
            Audit.Add("INDICE | "+Title(Next()));return Feedback;
        }
        public Equipment Required(TaskAction action)
        {
            if(action==TaskAction.LockElectrical||action==TaskAction.LockFluid)return Equipment.Padlock;
            if(action==TaskAction.Verify)return Equipment.Tester;
            if(action==TaskAction.Remove)return Equipment.Spanner;
            if(action==TaskAction.Fit)return Case.Part;
            return Equipment.None;
        }
        public bool Try(TaskAction action,Equipment held=Equipment.None,int choice=-1,Hazard hazards=Hazard.None)
        {
            if(Complete) {Feedback="Mission terminee. Consultez le bilan.";return false;}
            if(!Tasks().Contains(action)){Feedback="Cet organe ne concerne pas ce cas.";return false;}
            if(Done(action)){Feedback="Deja valide : "+Title(action);return false;}
            Actions++;
            if(action!=TaskAction.Job&&!Done(TaskAction.Job))return Deny("L'ordre de travail n'est pas consulte.");
            bool clues=Done(TaskAction.Clue0)&&Done(TaskAction.Clue1)&&Done(TaskAction.Clue2);
            bool isolated=Done(TaskAction.IsolateElectrical)&&(!Case.HasFluid||Done(TaskAction.IsolateFluid));
            bool locked=Done(TaskAction.LockElectrical)&&(!Case.HasFluid||Done(TaskAction.LockFluid));
            switch(action)
            {
                case TaskAction.Diagnose:
                    if(!clues)return Deny("Recueillez les trois indices avant de conclure.");
                    if(choice!=Case.Diagnosis)return Deny("Diagnostic incompatible avec les indices. Relisez les observations du carnet.");break;
                case TaskAction.Hazards:
                    if(!clues)return Deny("Lisez les indices et la plaque des energies.");
                    if(hazards!=Case.Risks)return Deny("Votre analyse ne correspond pas aux energies et dangers observes. Verifiez la plaque.");break;
                case TaskAction.Stop:
                    if(!Done(TaskAction.Diagnose)||!Done(TaskAction.Hazards))return Deny("Diagnostic et analyse des risques requis avant la preparation de maintenance.");break;
                case TaskAction.IsolateElectrical:case TaskAction.IsolateFluid:
                    if(!Stopped)return Deny("L'arret simule n'a pas ete commande.",true);break;
                case TaskAction.LockElectrical:
                    if(!Done(TaskAction.IsolateElectrical))return Deny("Le sectionneur electrique n'est pas separe.",true);break;
                case TaskAction.LockFluid:
                    if(!Done(TaskAction.IsolateFluid))return Deny("La source sous pression n'est pas separee.",true);break;
                case TaskAction.Restrain:
                    if(!isolated||!locked)return Deny("Effectuez la separation et condamnation du modele avant la retenue mecanique.",true);break;
                case TaskAction.Release:
                    if(!isolated||!locked)return Deny("Toutes les sources doivent etre separees et condamnees.",true);
                    if(Case.HasGravity&&!Done(TaskAction.Restrain))return Deny("La retenue du coulisseau manque.",true);break;
                case TaskAction.Verify:
                    if(!Done(TaskAction.Release))return Deny("Energies residuelles non traitees dans le modele.",true);break;
                case TaskAction.Cordon:
                    if(!Done(TaskAction.Verify))return Deny("Terminez la verification simulee avant le balisage.");break;
                case TaskAction.Permit:
                    if(!Done(TaskAction.Cordon))return Deny("Verification et balisage requis avant l'autorisation.");break;
                case TaskAction.Open:
                    if(!Safe)return Deny("Acces bloque : machine non securisee ou autorisation absente.",true);break;
                case TaskAction.Remove:
                    if(!Safe||!GuardOpen)return Deny("N'intervenez pas sur une machine non securisee ou un carter ferme.",true);break;
                case TaskAction.Fit:
                    if(!Done(TaskAction.Remove)||!GuardOpen)return Deny("La piece defectueuse doit etre deposee dans la zone securisee.",true);break;
                case TaskAction.Adjust:
                    if(!Done(TaskAction.Fit))return Deny("Montez d'abord la piece correcte.");
                    if(choice!=Case.Adjustment)return Deny("Ce reglage ne correspond pas a la fiche du modele.");break;
                case TaskAction.Close:
                    if(!Done(TaskAction.Adjust))return Deny("Montage et controle d'alignement requis.");break;
                case TaskAction.Check:
                    if(!Done(TaskAction.Close))return Deny("Refermez le protecteur avant le controle final.",true);break;
                case TaskAction.Report:
                    if(!Done(TaskAction.Check))return Deny("Le controle final manque.");
                    if(choice!=0)return Deny("Le compte rendu doit conserver la machine consignee, signalee et en attente de remise en service autorisee.");break;
            }
            var required=Required(action);
            if(required!=Equipment.None&&held!=required)return Deny("Objet requis : "+ToolName(required)+". Choisissez-le au magasin.");
            done.Add(action);Feedback="VALIDE : "+Title(action)+".";
            if(action>=TaskAction.Clue0&&action<=TaskAction.Clue2)Feedback=Case.Clues[(int)action-(int)TaskAction.Clue0];
            if(action==TaskAction.Fit)Feedback="Piece correcte montee. Effectuez le reglage de la fiche.";
            if(action==TaskAction.Check)Feedback="Controle statique du modele valide. Aucune remise sous energie effectuee.";
            Audit.Add("OK | "+Title(action));return true;
        }
        public static string ToolName(Equipment tool)
        {
            switch(tool){case Equipment.Padlock:return "cadenas";case Equipment.Tester:return "controleur de formation";case Equipment.Spanner:return "cle de maintenance";
                case Equipment.Sensor:return "capteur optique";case Equipment.Coupling:return "raccord pneumatique";case Equipment.LimitSwitch:return "detecteur de position";case Equipment.Motor:return "moteur de remplacement";default:return "mains libres";}
        }
        public static string Title(TaskAction a)
        {
            switch(a){
                case TaskAction.Job:return "Lire l'ordre a l'accueil";case TaskAction.Clue0:return "Consulter l'historique machine";case TaskAction.Clue1:return "Observer le composant";case TaskAction.Clue2:return "Lire la plaque des energies";
                case TaskAction.Diagnose:return "Conclure le diagnostic";case TaskAction.Hazards:return "Identifier les risques";case TaskAction.Stop:return "Commander l'arret";
                case TaskAction.IsolateElectrical:return "Separer l'electricite";case TaskAction.IsolateFluid:return "Separer le circuit sous pression";
                case TaskAction.LockElectrical:return "Condamner le sectionneur";case TaskAction.LockFluid:return "Condamner la source sous pression";
                case TaskAction.Restrain:return "Poser la retenue mecanique simulee";case TaskAction.Release:return "Traiter les energies residuelles";
                case TaskAction.Verify:return "Verifier la mise en securite simulee";case TaskAction.Cordon:return "Baliser la zone";case TaskAction.Permit:return "Valider l'autorisation d'intervention";
                case TaskAction.Open:return "Ouvrir le protecteur";case TaskAction.Remove:return "Deposer la piece defectueuse";case TaskAction.Fit:return "Monter la piece de remplacement";
                case TaskAction.Adjust:return "Regler selon la fiche";case TaskAction.Close:return "Refermer le protecteur";case TaskAction.Check:return "Effectuer le controle statique final";default:return "Deposer le compte rendu a l'accueil";
            }
        }
    }
}
