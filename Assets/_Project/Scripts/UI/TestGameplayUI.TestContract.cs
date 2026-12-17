using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Data;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// CONTRAT TEST (à supprimer avant la sortie) : ouvre la Planification comme si toutes les recherches étaient
    /// faites, pour essayer l'interface avec tous les réglages. Il n'existe que dans l'interface : ni sauvegardé,
    /// ni compté dans les contrats, et sa conception ne peut pas être lancée.
    /// Pour le retirer : supprimer ce fichier, puis chercher « CONTRAT TEST », « isTest » et « TEST_CONTRACT_ID » dans le code.
    /// </summary>
    public partial class TestGameplayUI
    {
        private const int TEST_CONTRACT_ID = -99;
        private const string TEST_FIRST_RIDE = "wooden";
        private const float TEST_REQUIREMENT_SHARE = 0.3f;   // exigences à 30 % des limites
        private Contract testContract;

        private void OpenTestContract()
        {
            if (testContract == null) testContract = CreateTestContract(GameDatabase.GetCoaster(TEST_FIRST_RIDE));
            draft = null;
            OpenWorkshop(TEST_CONTRACT_ID);
        }

        private Contract CreateTestContract(CoasterData type)
        {
            var c = new Contract
            {
                id = TEST_CONTRACT_ID, isTest = true, rideTypeId = type.id, coasterType = type.coasterType,
                title = $"[TEST] {type.coasterName} · toutes les recherches faites", clientName = "Test",
                durationMonths = 36, monthsRemaining = 36,
                primaryAudience = Audience.Family, secondaryAudience = Audience.Youth
            };
            CoasterStats limits = GameManager.Coasters.Evaluate(new CoasterDesign { coasterId = type.id }, c);
            float minSpeed = CalculationSystem.MinSpeed(type);
            c.requirements = new ContractRequirements
            {
                minSpeed = Mathf.Round(Mathf.Lerp(minSpeed, Mathf.Max(minSpeed, limits.speedCap), TEST_REQUIREMENT_SHARE)),
                minTrackLength = Mathf.Round(Mathf.Lerp(limits.minLength, limits.maxLength, TEST_REQUIREMENT_SHARE)),
                minHeight = Mathf.Round(Mathf.Lerp(limits.minHeight, limits.maxHeight, TEST_REQUIREMENT_SHARE)),
                minInversions = type.maxInversions > 0 ? 1 : 0,
                minDecorLevel = 2,
                minAutomationLevel = 0      // laissé libre, pour voir les deux cas
            };
            return c;
        }

        /// <summary>Boutons de la première ligne : passer d'un type d'attraction à l'autre, ou quitter le test</summary>
        private void TestContractBar(Transform parent)
        {
            UIFactory.CreateButton(parent, "Type précédent", () => StepTestType(-1), UIFactory.Surface, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(parent, "Type suivant", () => StepTestType(1), UIFactory.Surface, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(parent, "Quitter le test", () =>
            {
                testContract = null;
                draft = null;
                workshopContractId = -1;
                SwitchTab(Tab.Contracts);
            }, UIFactory.Surface, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
        }

        private void StepTestType(int direction)
        {
            var types = new List<CoasterData>(GameDatabase.Coasters);
            int i = types.FindIndex(t => t.id == testContract.rideTypeId);
            testContract = CreateTestContract(types[(i + direction + types.Count) % types.Count]);
            draft = null;
            MarkDirty();
        }
    }
}
