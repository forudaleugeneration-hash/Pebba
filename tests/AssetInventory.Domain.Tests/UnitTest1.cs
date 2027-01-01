using AssetInventory.Desktop.Models;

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
    }
}
