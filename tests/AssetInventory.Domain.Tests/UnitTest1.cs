using AssetInventory.Desktop.Models;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Domain.Tests
{
    public class ComponentCompatibilityTests
    {
        [Test]
        public void M2Nvme5WorksInM2Pcie4Slot()
        {
            Assert.That(
                MatrixPcCompatibilityValidator.TryCheckStorageCompatibility(
                    "M.2 PCIe 4.0",
                    "M.2 NVMe PCIe 5.0",
                    out _),
                Is.True);
        }

        [Test]
        public void NvmeDriveDoesNotFitSataSlot()
        {
            Assert.That(
                MatrixPcCompatibilityValidator.TryCheckStorageCompatibility(
                    "SATA III",
                    "M.2 NVMe PCIe 4.0",
                    out _),
                Is.False);
        }

        [Test]
        public void NewerPcieGpuWorksInOlderPcieSlot()
        {
            var board = new DocumentComponentEntry
            {
                Title = "Board",
                Criteria = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["pciSlots"] = "PCIe 3.0 x16 ×1"
                }
            };
            var gpu = new DocumentComponentEntry
            {
                Title = "GPU",
                Criteria = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["pciInterface"] = "PCIe 5.0 x16"
                }
            };

            Assert.That(
                MatrixPcCompatibilityValidator.IsGpuCompatibleWithBoardSlots(board, gpu),
                Is.True);
        }

        [Test]
        public void RamSlotListsExcludeUnitsSelectedInOtherSlotsAndKeepReplacementSelection()
        {
            var dashboard = new InventoryDashboardViewModel();
            var ramTemplate = dashboard.TemplateGroups
                .SelectMany(group => group.Templates)
                .Single(template => template.Code == "RAM");
            var ramModel = new ModelEntryItem
            {
                ComponentCode = "RAM",
                ComponentTypeNumber = 4,
                ModelOrderNumber = 1,
                ModelName = "Test RAM",
                ReleaseYear = 2025
            };
            var units = Enumerable.Range(0, 6).Select(_ => ramModel.AddPhysicalUnit()).ToArray();
            ramTemplate.ModelEntries.Add(ramModel);

            var component = new DocumentComponentEntry
            {
                Code = "RAM",
                Title = ramModel.Title,
                ModelName = ramModel.ModelName,
                ComponentTypeNumber = ramModel.ComponentTypeNumber,
                ModelOrderNumber = ramModel.ModelOrderNumber
            };

            var pcGroup = new EquipmentGroupRow { Code = "PC" };
            var existingPc = new EquipmentUnitDetail { InventoryNumber = "PC-EXISTING" };
            existingPc.BoundComponentUnits.Add(units[5]);
            pcGroup.Units.Add(existingPc);
            dashboard.EquipmentGroups.Add(pcGroup);

            for (var index = 0; index < 4; index++)
            {
                var slot = new AssemblySlotItem { SlotIndex = index + 1 };
                slot.Options.Add(component);
                slot.SelectedComponent = component;
                slot.SetSelectedUnitSilent(units[index is 1 or 3 ? 3 : index]);
                dashboard.AssemblyRamSlots.Add(slot);
            }

            dashboard.RefreshAllComponentUnitPickers();

            var slot2 = dashboard.AssemblyRamSlots[1];
            var slot4 = dashboard.AssemblyRamSlots[3];
            Assert.That(slot4.SelectedUnit, Is.Not.SameAs(slot2.SelectedUnit));
            Assert.That(slot4.AvailableUnits, Does.Not.Contain(slot2.SelectedUnit));
            Assert.That(slot2.AvailableUnits, Does.Not.Contain(slot4.SelectedUnit));
            Assert.That(slot4.AvailableUnits, Does.Not.Contain(units[5]), "units already bound to a PC must never be available");
            Assert.That(slot4.AvailableUnits, Does.Contain(units[4]));

            slot4.SelectedUnit = units[4];
            dashboard.RefreshAllComponentUnitPickers();

            Assert.That(slot4.SelectedUnit, Is.SameAs(units[4]));
            Assert.That(slot2.AvailableUnits, Does.Not.Contain(units[4]));
        }
    }
}
