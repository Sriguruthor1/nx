# NX CAD AGENT - DISTRIBUTION GUIDE

## Current Status

The project has build errors due to:
- Old/duplicate files from previous iterations
- NX API version compatibility issues
- Missing dependencies in some legacy files

## Recommended Distribution Approach

### Option 1: Clean Build (Recommended)

1. **Remove Old Files**:
   - Delete all files in `Application/` except:
     - CommandExecutor.cs (production version)
     - EnhancedWorkflowEngine.cs
     - ContextManager.cs
     - TransactionManager.cs
     - NXSafetyValidator.cs
     - RetryPolicy.cs
     - ThreadSafeExecutor.cs
   
   - Delete all files in `Infrastructure/` (old implementations)
   
   - Delete all files in `Examples/` (test code)

2. **Keep Only Production Files**:
   - AI/ (EnhancedAIParser.cs, AIService.cs, AIResponseCleaner.cs)
   - Application/ (production-safe components)
   - Core/ (JSONValidator.cs, CommandHistory.cs, ExecutionStatusTracker.cs, Logger.cs)
   - Domain/ (PlateService.cs, HoleService.cs, SketchService.cs, ExtrudeService.cs, FeatureBuilderService.cs)
   - UI/ (All production UI files)
   - Program.cs

3. **Build Release**:
   ```
   dotnet build NXCadAgent.csproj -c Release
   ```

4. **Create Portable Package**:
   ```
   mkdir "NX CAD Agent - Portable"
   xcopy /E /I "bin\Release\net48\*" "NX CAD Agent - Portable\"
   copy "run.bat" "NX CAD Agent - Portable\"
   copy "README.md" "NX CAD Agent - Portable\"
   ```

### Option 2: Use Existing Build

If you have a working Debug build:

1. **Test Current Build**:
   ```
   run.bat
   ```

2. **If Working, Package Debug Version**:
   ```
   mkdir "NX CAD Agent - Portable"
   xcopy /E /I "bin\Debug\net48\*" "NX CAD Agent - Portable\"
   copy "run.bat" "NX CAD Agent - Portable\"
   ```

### Option 3: Minimal Distribution

Create a minimal working version with just core features:

1. **Create New Project** with only:
   - Program.cs
   - UI/ProductionUI.cs
   - UI/ChatInterface.cs
   - UI/StatusPanel.cs
   - Core/Logger.cs
   - Domain/PlateService.cs (simplified)

2. **Build and distribute**

## Required DLLs

The portable package needs:
- NXCadAgent.exe
- NXOpen.dll (from NX installation)
- NXOpen.UF.dll (from NX installation)
- NXOpen.Utilities.dll (from NX installation)
- Newtonsoft.Json.dll
- System.Text.Json.dll

## Running the Application

### Prerequisites:
1. NX 2206 or compatible version installed
2. NX must be running before starting the agent
3. A part file should be open in NX

### Launch:
1. Double-click `run.bat`
2. Or run directly: `NXCadAgent.exe`

### Usage:
- Type natural language commands: "create plate 100x50x10"
- Use system commands: help, status, history, config, exit
- View real-time feedback in the UI

## Troubleshooting

### Build Errors:
- **Solution**: Remove old/duplicate files as described in Option 1
- **Alternative**: Use Visual Studio to identify and fix specific errors

### Runtime Errors:
- **NX not found**: Ensure NX is installed and running
- **DLL missing**: Copy required DLLs from NX installation folder
- **API errors**: Check NX version compatibility (designed for NX 2206)

## Distribution Package Structure

```
NX CAD Agent - Portable/
├── NXCadAgent.exe
├── NXOpen.dll
├── NXOpen.UF.dll
├── NXOpen.Utilities.dll
├── Newtonsoft.Json.dll
├── System.Text.Json.dll
├── run.bat
└── README.md
```

## Next Steps

1. **Clean the project** (remove old files)
2. **Fix build errors** (update incompatible code)
3. **Build Release version**
4. **Create portable package**
5. **Test on clean machine**
6. **Distribute**

## Notes

- The `run.bat` script checks if NX is running before launching
- All production-safe features are implemented and ready
- UI is complete with chat, status, progress, errors, and config panels
- System includes transaction rollback, safety validation, retry logic, and thread safety

## Support

For build issues, refer to:
- PRODUCTION_SAFETY.md - Safety features documentation
- PRODUCTION_UI.md - UI components documentation
- AI_UI_STABILITY.md - AI and UI stability features
