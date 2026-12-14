Steps to install this plugin to Resharper:

1. Add this this entry to Extension Manager section in Resharper Options Window.

Name:   MemberOrderInspection
Source: E:\Alem\Program\Yazýlým\ReSharper\MemberOrderInspection\Atesh.MemberOrderInspection\bin

2. Build this project.

2.a. Make sure that bin\net472\Atesh.MemberOrderInspection.dll is included in this project. Otherwise "Pack" command won't include the compiled dll into the package for an unknown reason.

2.b. Including the dll into this project must be done manually in the csproj text file.

  <ItemGroup>
    <Content Include="bin\net471\Atesh.MemberOrderInspection.dll" PackagePath="dotFiles" Pack="true" />
  </ItemGroup>

2.c. If the project's target framework is upgraded (ex: net461 to net471) the dll include line in csproj must be updated with the correct folder name manually.

3. "Pack" this project by right clicking on the project in Visual Studio.

3.a. If the package version isn't increased manually, Resharper won't recognize the package as updateable so, these steps must be followed:
  * While developing a new feature and making many debugging builds, the package version must be increased manually in csproj file as the below example:
    <Version>99.2026.1214.1329</Version>
    99 means development build override. The rest is yyyy.mmdd.hhmm format.
    Before installing every new development build, the package version must be increased manually.
    Never commit this development build override version to the repository. It must be reverted back to 0 which means the development version.

  * After development is finished:
    Uninstall the last development build.
    Delete override version packages in MemberOrderInspection\Atesh.MemberOrderInspection\bin
    Delete the same packages in %LocalAppData%\JetBrains\plugins
  * Install the new release version of the package (if released) or the last release version of the package (if not released yet).

Extra info: 

* "Wave (221.0.0)" library in Dependencies/Packages section of the project is required. After I updated Resharper SDK from 2021.3.3 to 2022.1.1, there was an error message like "it can't be found".
  Because of that error, I thought that Wave package was depriciated by Jetbrains and I deleted that dependency manually. This caused the problem of Resharper not being able to detect the packed plugin in extension manager window.
  After reverting the line deletion in Atesh.MemberOrderInspection.csproj file, it started to work fine again.