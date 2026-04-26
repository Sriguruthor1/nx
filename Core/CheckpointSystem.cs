using System;
using System.IO;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    public class CheckpointSystem
    {
        private readonly Session _session;
        private readonly UFSession _ufSession;
        private string _checkpointPath;
        private bool _hasCheckpoint;

        public CheckpointSystem()
        {
            _session = Session.GetSession();
            _ufSession = UFSession.GetUFSession();
        }

        public bool CreateCheckpoint()
        {
            try
            {
                var workPart = _session.Parts.Work;
                if (workPart == null) return false;

                var tempDir = Path.Combine(Path.GetTempPath(), "NXCadAgent_Checkpoints");
                Directory.CreateDirectory(tempDir);

                _checkpointPath = Path.Combine(tempDir, $"checkpoint_{DateTime.Now:yyyyMMdd_HHmmss}.prt");

                var saveStatus = workPart.SaveAs(_checkpointPath);
                _hasCheckpoint = true;

                StructuredLogger.Log("Checkpoint created", new { Path = _checkpointPath });
                return true;
            }
            catch (Exception ex)
            {
                StructuredLogger.LogError("Checkpoint creation failed", ex);
                return false;
            }
        }

        public bool RestoreCheckpoint()
        {
            if (!_hasCheckpoint || string.IsNullOrEmpty(_checkpointPath))
            {
                StructuredLogger.LogWarning("No checkpoint available for restore");
                return false;
            }

            try
            {
                if (!File.Exists(_checkpointPath))
                {
                    StructuredLogger.LogError("Checkpoint file not found", new Exception(_checkpointPath));
                    return false;
                }

                var workPart = _session.Parts.Work;
                if (workPart != null)
                {
                    workPart.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, null);
                }

                var loadStatus = default(PartLoadStatus);
                var restoredPart = _session.Parts.Open(_checkpointPath, out loadStatus);
                _session.Parts.SetWork(restoredPart);

                StructuredLogger.Log("Checkpoint restored", new { Path = _checkpointPath });
                return true;
            }
            catch (Exception ex)
            {
                StructuredLogger.LogError("Checkpoint restore failed", ex);
                return false;
            }
        }

        public void ClearCheckpoint()
        {
            if (!string.IsNullOrEmpty(_checkpointPath) && File.Exists(_checkpointPath))
            {
                try
                {
                    File.Delete(_checkpointPath);
                    StructuredLogger.Log("Checkpoint cleared", new { Path = _checkpointPath });
                }
                catch (Exception ex)
                {
                    StructuredLogger.LogWarning("Failed to delete checkpoint file", new { Error = ex.Message });
                }
            }

            _checkpointPath = null;
            _hasCheckpoint = false;
        }

        public bool HasCheckpoint => _hasCheckpoint;
    }
}
