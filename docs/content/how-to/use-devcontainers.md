---
title: Use dev containers
layout: sub-navigation
sectionKey: How-to guides
order: 7
includeInBreadcrumbs: true
eleventyNavigation:
  parent: How-to guides
  key: Use dev containers
---
Use the pre-configured Dev Container (development container) to run a fully isolated development environment with all required SDKs and dependencies pre-installed.

## Install prerequisites

Before launching the container, ensure the following software is installed on the host machine:

- **Colima (MacOs) / Podman(Windows) **
- **Visual Studio Code**
- **Dev Containers Extension** for VS Code (extension ID: `ms-vscode-remote.remote-containers`)

**Note:** Docker Desktop requires licences that you may not have, Colima and Podman are free to use

### Colima
    ```bash
    brew install colima docker
    colima start --cpu 4 --memory 8
    ```
### Podman
    ```
    winget install RedHat.Podman
    podman machine init
    podman machine start
    ```

## Open the repository in the container

### VSCode
To mount and run the workspace inside Docker:

1. **Launch VS Code** and open the cloned repository folder.
2. **Open the Command Palette** (`Ctrl+Shift+P` on Windows/Linux, `Cmd+Shift+P` on macOS).
3. **Run the command:**
   ```text
   Dev Containers: Reopen in Container
   ```
4. **Wait for the build to complete.** VS Code will download the base image, execute the `Dockerfile` instructions, and install local development tools. Once completed, the terminal inside VS Code will operate within the Linux container.

### Rider
1. Open Rider 
2. **Remote Development**  -> **Dev Containers**
3. dotnet + playwright container
4. Wait for connection and build

#### Troubleshooting:
1. **Connect Rider to your container runtime:**
    - Open **Settings > Build, Execution, Deployment > Docker**.
    - Click **`+`**, select **Colima** (or **Podman**), confirm Rider displays **Connection successful**, and click **Save**.
2. **Open `.devcontainer/devcontainer.json`** in the editor (restart Rider once if you just configured the runtime).
3. **Launch the container:**
    - Click the blue **Dev Containers** cube icon in the left editor gutter (or right-click `devcontainer.json` in the Explorer) and select **Create Dev Container and Mount Sources…**.
   OR
    - Select "Create Dev Container and Mount Sources" from Search Everywhere menu (Shift & Shift)
4. **Connect and run setup:**
    - Wait for the image build to finish in the **Services** tool window, then click **Connect** when prompted.
    - Once the container IDE window opens, open the built-in terminal and run `make setup` to activate local Git hooks.


## Rebuild the container after changes

If the `.devcontainer/Dockerfile` or `.devcontainer/devcontainer.json` configuration is modified, rebuild the environment to apply the updates:

1. **Open the Command Palette.**
2. **Run the command:**
   ```text
   Dev Containers: Rebuild Container
   ```
