import re

with open("src/UnitTests/Worker/AiBotWorkOrderSagaTests.cs", "r") as f:
    content = f.read()

# Fix 1: Replace TestLogger<T> with non-generic test logger (no 'where T : class' constraint)
old_test_logger = '''    private sealed class TestLogger<T> : ILogger<T>
        where T : class
    {
        public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }'''

new_test_logger = '''    private sealed class TestLogger : ILogger
    {
        public IDisposable BeginScope(object? state) => NullScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }'''

content = content.replace(old_test_logger, new_test_logger)

# Fix 2: Add null check before ShouldContain
content = content.replace(
    'saga.Data.WorkOrder.Description.ShouldContain("AI Bot:")',
    'saga.Data.WorkOrder.Description.ShouldNotBeNull(); saga.Data.WorkOrder.Description!.ShouldContain("AI Bot:")'
)

with open("src/UnitTests/Worker/AiBotWorkOrderSagaTests.cs", "w") as f:
    f.write(content)

print("Fixed AiBotWorkOrderSagaTests.cs")

with open("src/UnitTests/UI.Shared/Wave3FeatureFlagsTests.cs", "r") as f:
    content = f.read()

# Fix 3: Add logger parameter to Wave3FeatureFlagsTests
old = "var saga = new AiBotWorkOrderSaga(bus, new CountingChatClientFactory()) { Data = new AiBotWorkOrderSagaState() };"
new = "var saga = new AiBotWorkOrderSaga(bus, new CountingChatClientFactory(), logger: NullLogger<AiBotWorkOrderSaga>.Instance) { Data = new AiBotWorkOrderSagaState() };"
content = content.replace(old, new)

with open("src/UnitTests/UI.Shared/Wave3FeatureFlagsTests.cs", "w") as f:
    f.write(content)

print("Fixed Wave3FeatureFlagsTests.cs")
