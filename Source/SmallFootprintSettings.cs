using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.GravshipSmallFootprint
{
    public class SmallFootprintSettings : ModSettings
    {
        private bool hasInitializedSelection;
        private bool hideOriginalOneTileStructures;
        private List<string> selectedDefNames = new List<string>();

        public bool HideOriginalOneTileStructures
        {
            get { return hideOriginalOneTileStructures; }
            set { hideOriginalOneTileStructures = value; }
        }

        private static readonly string[] DefaultSelectedDefNames =
        {
            "DeathrestCasket",
            "Hemopump",
            "HemogenAmplifier",
            "GlucosoidPump",
            "PsychofluidPump",
            "DeathrestAccelerator",
            "SchoolDesk",
            "Blackboard",
            "BandNode",
            "ToxifierGenerator",
            "GeneAssembler",
            "GeneBank",
            "GeneExtractor",
            "GrowthVat",
            "BurnoutMechlinkBooster",
            "MechbandDish",
            "WastepackAtomizer",
            "GeneProcessor",
            "MechBooster",
            "MechGestator",
            "LargeMechGestator",
            "SubcoreEncoder",
            "BasicRecharger",
            "StandardRecharger",
            "PilotConsole",
            "ChemfuelTank",
            "LargeChemfuelTank",
            "SmallThruster",
            "LargeThruster",
            "FuelOptimizer",
            "SignalJammer",
            "GravEngine",
            "GravshipShieldGenerator",
            "GravAnchor",
            "OrbitalScanner",
            "PassengerShuttle",
            "VoidMonolith"
        };

        public void InitializeDefaultsIfNeeded()
        {
            if (selectedDefNames == null)
            {
                selectedDefNames = new List<string>();
            }

            if (!hasInitializedSelection)
            {
                selectedDefNames = DefaultSelectedDefNames.ToList();
                hasInitializedSelection = true;
            }

            selectedDefNames = selectedDefNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        public bool IsSelected(string defName)
        {
            return selectedDefNames != null && selectedDefNames.Contains(defName);
        }

        public List<string> GetSelectedDefNames()
        {
            return selectedDefNames == null
                ? new List<string>()
                : new List<string>(selectedDefNames);
        }

        public void SetSelectedDefNames(IEnumerable<string> defNames)
        {
            selectedDefNames = (defNames ?? Enumerable.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            hasInitializedSelection = true;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref selectedDefNames, "selectedDefNames", LookMode.Value);
            Scribe_Values.Look(ref hasInitializedSelection, "hasInitializedSelection", false);
            Scribe_Values.Look(ref hideOriginalOneTileStructures, "hideOriginalOneTileStructures", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (selectedDefNames == null)
                {
                    selectedDefNames = new List<string>();
                }

                selectedDefNames = selectedDefNames
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
            }
        }
    }
}
