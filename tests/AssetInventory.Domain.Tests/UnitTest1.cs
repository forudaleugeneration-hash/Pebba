using System.Collections.ObjectModel;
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

        [TestCase("MOT")]
        [TestCase("CPU")]
        [TestCase("PSU")]
        [TestCase("OS")]
        [TestCase("MOU")]
        [TestCase("KEY")]
        public void CoreComponentPickersExcludeUnitsAlreadyBoundToOtherPcs(string code)
        {
            var dashboard = new InventoryDashboardViewModel();
            var template = dashboard.TemplateGroups
                .SelectMany(group => group.Templates)
                .Single(item => item.Code == code);
            var model = new ModelEntryItem
            {
                ComponentCode = code,
                ComponentTypeNumber = InventoryDashboardViewModel.GetComponentTypeNumber(code),
                ModelOrderNumber = 1,
                ModelName = $"Test {code}",
                ReleaseYear = 2025
            };
            var occupiedUnit = model.AddPhysicalUnit();
            var freeUnit = model.AddPhysicalUnit();
            var replacementUnit = model.AddPhysicalUnit();
            template.ModelEntries.Add(model);

            var component = new DocumentComponentEntry
            {
                Code = code,
                Title = model.Title,
                ModelName = model.ModelName,
                ComponentTypeNumber = model.ComponentTypeNumber,
                ModelOrderNumber = model.ModelOrderNumber
            };
            var existingPc = new EquipmentUnitDetail { InventoryNumber = "PC-EXISTING" };
            existingPc.BoundComponentUnits.Add(occupiedUnit);
            dashboard.EquipmentGroups.Single(group => group.Code == "PC").Units.Add(existingPc);
            SetAssemblyComponent(dashboard, code, component);

            dashboard.RefreshAllComponentUnitPickers();

            var availableUnits = GetCorePicker(dashboard, code);
            Assert.That(availableUnits, Does.Not.Contain(occupiedUnit));
            Assert.That(availableUnits, Does.Contain(freeUnit));

            SetSelectedCoreUnit(dashboard, code, freeUnit);
            SetSelectedCoreUnit(dashboard, code, replacementUnit);
            Assert.That(GetSelectedCoreUnit(dashboard, code), Is.SameAs(replacementUnit));
        }

        private static void SetAssemblyComponent(
            InventoryDashboardViewModel dashboard,
            string code,
            DocumentComponentEntry component)
        {
            switch (code)
            {
                case "MOT": dashboard.AssemblyBoard = component; break;
                case "CPU": dashboard.AssemblyCpu = component; break;
                case "PSU": dashboard.AssemblyPsu = component; break;
                case "OS": dashboard.AssemblyOs = component; break;
                case "MOU": dashboard.AssemblyMouse = component; break;
                case "KEY": dashboard.AssemblyKeyboard = component; break;
                default: throw new ArgumentOutOfRangeException(nameof(code), code, null);
            }
        }

        private static ObservableCollection<ComponentUnitItem> GetCorePicker(InventoryDashboardViewModel dashboard, string code) =>
            code switch
            {
                "MOT" => dashboard.AvailableBoardUnits,
                "CPU" => dashboard.AvailableCpuUnits,
                "PSU" => dashboard.AvailablePsuUnits,
                "OS" => dashboard.AvailableOsUnits,
                "MOU" => dashboard.AvailableMouseUnits,
                "KEY" => dashboard.AvailableKeyboardUnits,
                _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
            };

        private static ComponentUnitItem? GetSelectedCoreUnit(InventoryDashboardViewModel dashboard, string code) =>
            code switch
            {
                "MOT" => dashboard.SelectedAssemblyBoardUnit,
                "CPU" => dashboard.SelectedAssemblyCpuUnit,
                "PSU" => dashboard.SelectedAssemblyPsuUnit,
                "OS" => dashboard.SelectedAssemblyOsUnit,
                "MOU" => dashboard.SelectedAssemblyMouseUnit,
                "KEY" => dashboard.SelectedAssemblyKeyboardUnit,
                _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
            };

        private static void SetSelectedCoreUnit(
            InventoryDashboardViewModel dashboard,
            string code,
            ComponentUnitItem unit)
        {
            switch (code)
            {
                case "MOT": dashboard.SelectedAssemblyBoardUnit = unit; break;
                case "CPU": dashboard.SelectedAssemblyCpuUnit = unit; break;
                case "PSU": dashboard.SelectedAssemblyPsuUnit = unit; break;
                case "OS": dashboard.SelectedAssemblyOsUnit = unit; break;
                case "MOU": dashboard.SelectedAssemblyMouseUnit = unit; break;
                case "KEY": dashboard.SelectedAssemblyKeyboardUnit = unit; break;
                default: throw new ArgumentOutOfRangeException(nameof(code), code, null);
            }
        }
    }
}
