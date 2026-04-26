using System;
using NXOpen;
using NXOpen.Features;

namespace NXCadAgent.Core.Interfaces
{
    /// <summary>
    /// STEP 1: Interface Abstraction for CAD Service
    /// Decouples domain logic from infrastructure
    /// </summary>
    public interface ICadService
    {
        /// <summary>
        /// Create plate with dimensions
        /// </summary>
        object CreatePlate(double length, double width, double height);

        /// <summary>
        /// Create hole with diameter
        /// </summary>
        Feature CreateHole(double diameter);

        /// <summary>
        /// Create sketch rectangle
        /// </summary>
        Sketch CreateSketchRectangle(double length, double width);

        /// <summary>
        /// Extrude sketch to height
        /// </summary>
        Feature ExtrudeBody(Sketch sketch, double height);

        /// <summary>
        /// Check if CAD system is ready
        /// </summary>
        bool IsReady();
    }
}
