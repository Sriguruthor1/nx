using System;
using System.IO;
using NXOpen;
using NXOpen.Assemblies;
using NXCadAgent.Core;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Assembly Operations
    /// Handles assembly creation, component addition, positioning
    /// </summary>
    public class AssemblyService
    {
        private readonly Session _session;
        private readonly CADStateManager _state;

        public AssemblyService()
        {
            _session = NXSession.Instance.GetSession();
            _state = CADStateManager.Instance;
        }

        private Part WorkPart => _session.Parts.Work;

        // ============================================================
        // ASSEMBLY CREATION
        // ============================================================

        /// <summary>
        /// Create new assembly
        /// </summary>
        public AssemblyResult CreateAssembly(string assemblyName = "Assembly1")
        {
            try
            {
                Logger.Log($"Creating assembly: {assemblyName}");

                // Create new part as assembly
                PartLoadStatus loadStatus;
                Part assemblyPart = _session.Parts.NewDisplay(assemblyName, Part.Units.Millimeters, out loadStatus);
                loadStatus.Dispose();

                if (assemblyPart == null)
                    throw new Exception("Failed to create assembly part");

                _state.CurrentPart = assemblyPart;

                Logger.LogSuccess($"Assembly created: {assemblyPart.Name}");

                return new AssemblyResult
                {
                    Success = true,
                    Assembly = assemblyPart,
                    AssemblyName = assemblyName
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateAssembly failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // COMPONENT OPERATIONS
        // ============================================================

        /// <summary>
        /// Add component to assembly
        /// </summary>
        public Component AddComponent(string partPath, string componentName = null)
        {
            try
            {
                Logger.Log($"Adding component: {partPath}");

                if (WorkPart == null)
                    throw new Exception("No work part (assembly) found");

                if (!File.Exists(partPath))
                    throw new Exception($"Part file not found: {partPath}");

                // Load component part
                PartLoadStatus loadStatus;
                Part componentPart = _session.Parts.Open(partPath, out loadStatus);
                loadStatus.Dispose();

                if (componentPart == null)
                    throw new Exception($"Failed to load component: {partPath}");

                // Add component to assembly
                Component component = WorkPart.ComponentAssembly.AddComponent(componentPart, "None", componentName ?? componentPart.Name, Point3d.Origin, Matrix3x3.Identity, -1, out loadStatus, true);
                loadStatus.Dispose();

                if (component == null)
                    throw new Exception("Failed to add component to assembly");

                Logger.LogSuccess($"Component added: {component.Name}");

                return component;
            }
            catch (Exception ex)
            {
                Logger.LogError($"AddComponent failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Set component position
        /// </summary>
        public void SetPosition(Component component, double x, double y, double z)
        {
            try
            {
                Logger.Log($"Setting position for {component.Name}: ({x}, {y}, {z})");

                if (component == null)
                    throw new ArgumentNullException(nameof(component));

                // Create transformation matrix
                Matrix3x3 orientation = Matrix3x3.Identity;
                Point3d origin = new Point3d(x, y, z);

                // Move component
                ComponentPositioner positioner = WorkPart.ComponentAssembly.Positioner;
                positioner.ClearNetwork();
                positioner.PrimaryArrangement = WorkPart.ComponentAssembly.Arrangements.DefaultArrangement;
                positioner.BeginAssemblyConstraints();

                Network network = positioner.EstablishNetwork();
                ComponentNetwork componentNetwork = (ComponentNetwork)network;
                componentNetwork.MoveObjectsState = true;
                componentNetwork.NetworkArrangementsMode = ComponentNetwork.ArrangementsMode.Existing;

                // Apply transformation
                Arrangement arrangement = componentNetwork.Arrangements[0];
                ComponentPositionerEvaluator evaluator = positioner.CreateEvaluator();
                
                // Set position
                component.SetCoordinateSystemOfOccurrence(Assemblies.Orientation.Wcs, origin, orientation);

                positioner.ClearNetwork();
                positioner.EndAssemblyConstraints();

                // Refresh display
                WorkPart.Views.WorkView.Fit();
                WorkPart.Views.Refresh();

                Logger.LogSuccess($"Position set for {component.Name}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"SetPosition failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Set component position (simplified version)
        /// </summary>
        public void SetPositionSimple(Component component, double x, double y, double z)
        {
            try
            {
                Logger.Log($"Setting position (simple) for {component.Name}: ({x}, {y}, {z})");

                if (component == null)
                    throw new ArgumentNullException(nameof(component));

                // Create transformation
                Matrix3x3 orientation = Matrix3x3.Identity;
                Point3d origin = new Point3d(x, y, z);

                // Apply transformation directly
                component.SetCoordinateSystemOfOccurrence(Assemblies.Orientation.Wcs, origin, orientation);

                // Refresh display
                if (WorkPart?.Views?.WorkView != null)
                {
                    WorkPart.Views.WorkView.Fit();
                    WorkPart.Views.Refresh();
                }

                Logger.LogSuccess($"Position set for {component.Name}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"SetPositionSimple failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // ASSEMBLY QUERIES
        // ============================================================

        /// <summary>
        /// Get all components in assembly
        /// </summary>
        public Component[] GetAllComponents()
        {
            try
            {
                if (WorkPart == null || WorkPart.ComponentAssembly == null)
                    return new Component[0];

                Component rootComponent = WorkPart.ComponentAssembly.RootComponent;
                if (rootComponent == null)
                    return new Component[0];

                Component[] components = rootComponent.GetChildren();
                Logger.Log($"Found {components.Length} components in assembly");

                return components;
            }
            catch (Exception ex)
            {
                Logger.LogError($"GetAllComponents failed: {ex.Message}");
                return new Component[0];
            }
        }

        /// <summary>
        /// Get component by name
        /// </summary>
        public Component GetComponentByName(string name)
        {
            try
            {
                Component[] components = GetAllComponents();
                foreach (Component comp in components)
                {
                    if (comp.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        Logger.Log($"Found component: {comp.Name}");
                        return comp;
                    }
                }

                Logger.LogWarning($"Component not found: {name}");
                return null;
            }
            catch (Exception ex)
            {
                Logger.LogError($"GetComponentByName failed: {ex.Message}");
                return null;
            }
        }
    }

    public class AssemblyResult
    {
        public bool Success { get; set; }
        public Part Assembly { get; set; }
        public string AssemblyName { get; set; }
    }
}
