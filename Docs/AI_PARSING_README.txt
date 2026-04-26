========================================
AI PARSING LAYER - README
========================================

WHAT IS THIS?
-------------
A controlled AI integration layer that converts user text to structured JSON.

Key principle: AI ONLY returns data, never executes NX operations.


EXAMPLE
-------
Input:  "create plate 100x50x10"

Output: {
          "intent": "create_plate",
          "length": 100,
          "width": 50,
          "height": 10
        }

Then: Application layer executes the command


HOW TO USE
----------

// 1. Initialize
EnhancedAIParser parser = new EnhancedAIParser(useAI: true);
CommandExecutor executor = new CommandExecutor();

// 2. Parse user input
ParsedCommand parsed = parser.ParseToJson("create plate 100x50x10");

// 3. Execute
ExecutionResult result = executor.Execute(parsed);

// 4. Check result
if (result.Success)
    Console.WriteLine($"✓ {result.Message}");


FEATURES
--------
✓ AI converts text to JSON (no execution)
✓ Fallback to regex if AI fails
✓ Application layer controls execution
✓ Type-safe structured data
✓ Easy to test and extend


FILES
-----
Implementation:
- AI/EnhancedAIParser.cs
- Application/CommandExecutor.cs
- Tests/AIParsingLayerTest.cs

Documentation:
- Docs/AI_PARSING_MASTER_INDEX.txt (start here)
- Docs/AI_PARSING_QUICK_REF.txt
- Docs/AI_PARSING_LAYER.txt
- Docs/AI_PARSING_VISUAL.txt
- Docs/AI_PARSING_IMPLEMENTATION_SUMMARY.txt
- Docs/AI_PARSING_INTEGRATION.txt


QUICK TEST
----------
AIParsingLayerTest.RunTest();


DOCUMENTATION
-------------
Start with: Docs/AI_PARSING_MASTER_INDEX.txt


========================================
