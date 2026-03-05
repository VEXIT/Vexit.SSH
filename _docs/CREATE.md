|              |                                                       |
| ------------ | ----------------------------------------------------- |
| Copyright    | © VEXIT ® 2025 , www.vexit.com , Tomorrow is today... |
| Author       | Vex Tatarevic                                         |
| Date Created | 2025-12-18                                            |
| Date Updated |                                                       |

# Vexit.SSH - Creation Guide

## Create Workspace

Open terminal (GitBash on Windows) and type commands to create workspace

```bash
mkdir ~/dev
cd ~/dev
```
Now you should be inside `~/dev` folder.

> **NOTE:** From this point forward, all commands should be run from the workspace root folder !


## Create .NET Class Library Project

```bash
dotnet new classlib --name Vexit.SSH
```

## Organize Project Structure

Move project files to src folder and create required directories:

```bash
# Create src directory first
mkdir -p Vexit.SSH/src

# Move all files from Vexit.SSH into Vexit.SSH/src
mv Vexit.SSH/* Vexit.SSH/src/

# Create _docs directory
mkdir -p Vexit.SSH/_docs
```

Your project structure should now be:
```
~/dev/Vexit.SSH/
├── _docs/
└── src/
```

## Add NuGet Packages

```bash
dotnet add Vexit.SSH/src package SSH.NET  # Required for SSH operations
```

- Verify package list:

  ```bash
  dotnet list Vexit.SSH/src package
  ```

## Add Project References

```bash
dotnet add Vexit.SSH/src reference Vexit/src
```

## Generate .gitignore file

```bash
dotnet new gitignore --output Vexit.SSH/src
```

- You should see the .gitignore file generated in the Vexit.SSH/src folder.



## Set Initial Version

- Set the initial version in **Vexit.SSH.csproj**:

  ```xml
  <PropertyGroup>
    <Version>1.0.0</Version>  // <= Add this line
  </PropertyGroup>
  ```

  **OR** run this script to add it automatically:

  ```bash
  # Add version to Vexit.SSH.csproj
  sed -i '/<\/PropertyGroup>/i\    <Version>1.0.0<\/Version>' Vexit.SSH/src/Vexit.SSH.csproj
  ```


## Create Test Project - Automatically

Run the script:

```bash
Vexit.Scripts/create-dotnet-unittests-project.sh Vexit.SSH/src
```
- This will create Vexit.SSH.Tests project in the Vexit.SSH directory.

Move the test project to the tests folder:

```bash
# Move Vexit.SSH.Tests to tests folder
mv Vexit.SSH/Vexit.SSH.Tests Vexit.SSH/tests
```

Your project structure should now be:
```
~/dev/Vexit.SSH/
├── _docs/
├── src/
└── tests/          # Contains Vexit.SSH.Tests project files
```


## Create Test Project - Manually

### Create Project

We will create a separate test project for unit tests.

- Create the test project inside Vexit.SSH directory:

  ```bash
  dotnet new classlib --output Vexit.SSH/Vexit.SSH.Tests
  ```

  > **NOTE:** We use `classlib` template (instead of xunit template) and add xUnit packages manually, instead of creating from `xunit` template (dotnet new xunit), to make sure xUnit version is the latest available. `Microsoft.NET.Test.Sdk` is required for .NET compatibility with Moq and other test dependencies.

- Delete the initial template file `Class1.cs`

  ```bash
  rm Vexit.SSH/Vexit.SSH.Tests/Class1.cs
  ```


### Organize Test Project Structure

Move the test project to the tests folder:

```bash
# Move Vexit.SSH.Tests to tests folder
mv Vexit.SSH/Vexit.SSH.Tests Vexit.SSH/tests
```

Your project structure should now be:
```
~/dev/Vexit.SSH/
├── _docs/
├── src/
└── tests/          # Contains Vexit.SSH.Tests project files
```

### Generate .gitignore file

```bash
dotnet new gitignore --output Vexit.SSH/tests
```

- You should see the .gitignore file generated in the Vexit.SSH/tests folder.

### Add NuGet Packages

```bash
dotnet add Vexit.SSH/tests package Microsoft.NET.Test.Sdk                    # Test SDK required for .NET compatibility with test frameworks
dotnet add Vexit.SSH/tests package xunit                                     # xUnit testing framework
dotnet add Vexit.SSH/tests package xunit.runner.visualstudio                 # Test runner for Visual Studio and dotnet test
dotnet add Vexit.SSH/tests package Moq                                       # Mocking framework for creating test doubles and isolating dependencies
dotnet add Vexit.SSH/tests package FluentAssertions                          # Fluent API for more readable and expressive test assertions
```

- Verify project contains the added packages:

  ```bash
  dotnet list Vexit.SSH/tests package
  ```


### Add Project References

```bash
dotnet add Vexit.SSH/tests reference Vexit.SSH/src
```

### Add Dummy Test

Create a basic test file to verify the test setup is working:

```bash
# Create dummy test file to verify test setup
cat > Vexit.SSH/tests/DummyTest.cs << 'EOF'
using Xunit;

namespace Vexit.SSH.Tests;

public class DummyTest
{
    [Fact]
    public void Should_Pass()
    {
        // Arrange
        var expected = true;

        // Act
        var actual = true;

        // Assert
        Assert.Equal(expected, actual);
    }
}
EOF
```

### Build Test Project

```bash
dotnet build Vexit.SSH/tests
```

- You should see a successful build output.

### Run Tests

Below are a few different ways to run tests:

- Run tests - this command shows just the summary of the test execution

  ```bash
  dotnet test Vexit.SSH/tests
  ```

- Run tests list - shows all test names

  ```bash
  dotnet test Vexit.SSH/tests --list-tests
  ```

- Run tests with detailed console output

  ```bash
  dotnet test Vexit.SSH/tests --logger "console;verbosity=normal"
  ```

- Run tests and generate an HTML report inside `TestResults/TestResults.html`

  ```bash
  dotnet test Vexit.SSH/tests --logger "html;LogFileName=TestResults.html"
  ```




---

*© VEXIT ® 2025 | All rights reserved. | [www.vexit.com](https://www.vexit.com) | Tomorrow is today...®*