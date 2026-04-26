using System;
using System.IO;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Handles all part file operations - create, open, save, close
    /// </summary>
    public class PartManager
    {
        private readonly Session _session;
        private readonly UFSession _ufSession;

        public PartManager()
        {
            _session   = NXSession.Instance.GetSession();
            _ufSession = NXSession.Instance.GetUFSession();
        }

        /// <summary>
        /// Create a new part file in Modeling mode
        /// </summary>
        /// <param name="partName">Name of the part (without .prt)</param>
        /// <param name="outputDir">Directory to save the part</param>
        /// <param name="units">0 = Inches, 1 = Millimeters</param>
        /// <returns>Newly created Part</returns>
        public Part CreateNewPart(string partName, string outputDir, int units = 1)
        {
            try
            {
                if (!Directory.Exists(outputDir))
                    Directory.CreateDirectory(outputDir);

                string fullPath = Path.Combine(outputDir, partName + ".prt");

                FileNew fileNew = _session.Parts.FileNew();
                fileNew.TemplateFileName = GetTemplate(units);
                fileNew.ApplicationName  = "ModelTemplate";
                fileNew.Units            = units == 1 ? Part.Units.Millimeters : Part.Units.Inches;
                fileNew.NewFileName      = fullPath;
                fileNew.MasterFileName   = "";
                fileNew.UseBlankTemplate = false;

                NXObject nxObj = fileNew.Commit();
                fileNew.Destroy();

                Logger.Log("Part created: " + fullPath);
                return _session.Parts.Work;
            }
            catch (Exception ex)
            {
                Logger.LogError("CreateNewPart failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Open an existing part file
        /// </summary>
        public Part OpenPart(string fullPath)
        {
            try
            {
                PartLoadStatus loadStatus;
                Part part = _session.Parts.Open(fullPath, out loadStatus);
                Logger.Log("Part opened: " + fullPath);
                return part;
            }
            catch (Exception ex)
            {
                Logger.LogError("OpenPart failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Save the current work part
        /// </summary>
        public void SavePart()
        {
            try
            {
                Part workPart = _session.Parts.Work;
                workPart.Save(BasePart.SaveComponents.True, BasePart.CloseAfterSave.False);
                Logger.Log("Part saved: " + workPart.FullPath);
            }
            catch (Exception ex)
            {
                Logger.LogError("SavePart failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Save part to a new path
        /// </summary>
        public void SavePartAs(string newFullPath)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                workPart.SaveAs(newFullPath);
                Logger.Log("Part saved as: " + newFullPath);
            }
            catch (Exception ex)
            {
                Logger.LogError("SavePartAs failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Close the current work part
        /// </summary>
        public void ClosePart(bool saveBeforeClose = true)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                if (saveBeforeClose) SavePart();
                workPart.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, null);
                Logger.Log("Part closed.");
            }
            catch (Exception ex)
            {
                Logger.LogError("ClosePart failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Get the NX template path based on units
        /// </summary>
        private string GetTemplate(int units)
        {
            string fullTemplate = @"C:\Program Files\Siemens\NX2206\LOCALIZATION\prc\simpl_chinese\startup\model-plain-1-mm-template.prt";
            if (units == 0)
                fullTemplate = @"C:\Program Files\Siemens\NX2206\LOCALIZATION\prc\simpl_chinese\startup\model-plain-1-in-template.prt";
            return File.Exists(fullTemplate) ? fullTemplate : "";
        }
    }
}
