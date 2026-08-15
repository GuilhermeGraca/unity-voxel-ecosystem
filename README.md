<a id="readme-top"></a>

<!-- PROJECT LOGO & HEADER -->
<br />
<div align="center">
  <a href="https://github.com/GuilhermeGraca/unity-voxel-ecosystem">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="preview/Unity_White.svg">
      <source media="(prefers-color-scheme: light)" srcset="preview/Unity_2021.svg">
      <img alt="Project Logo" src="preview/Unity_2021.svg" width="100" height="100">
    </picture>
  </a>

  <h3 align="center">Unity Voxel Ecosystem</h3>

  <p align="center">
    A procedural 3D world engine combined with autonomous agents driven by Reinforcement Learning. It creates a dynamic ecosystem where creatures navigate and interact with a generated terrain in real time.
    <br />
    <br />
    <a href="#about-the-project"><strong>Explore the Documentation »</strong></a>
    <br />
    <br />
    <a href="https://github.com/GuilhermeGraca/unity-voxel-ecosystem/issues">Report Bug</a>
    &middot;
    <a href="https://github.com/GuilhermeGraca/unity-voxel-ecosystem/issues">Request Feature</a>
  </p>
</div>

<!-- TABLE OF CONTENTS -->
<details>
  <summary>Table of Contents</summary>
  <ol>
    <li>
      <a href="#about-the-project">About The Project</a>
      <ul>
        <li><a href="#built-with">Built With</a></li>
        <li><a href="#features--key-highlights">Features & Key Highlights</a></li>
      </ul>
    </li>
    <li><a href="#lessons-learned">Lessons Learned</a></li>
    <li>
      <a href="#getting-started">Getting Started</a>
      <ul>
        <li><a href="#prerequisites">Prerequisites</a></li>
        <li><a href="#installation--running-locally">Installation & Running Locally</a></li>
      </ul>
    </li>    
    <li><a href="#usage">Usage</a></li>
    <li><a href="#contact">Contact</a></li>
    <li><a href="#acknowledgments">Acknowledgments</a></li>
  </ol>
</details>

---

<!-- ABOUT THE PROJECT -->
## About The Project

<div align="center">


https://github.com/user-attachments/assets/f64726de-68d6-47d7-94fc-593870018d2e


  <br />
  <p align="center">
    <em>If the embedded video above is not displaying correctly, <a href="preview/worldandagentintegrationproject.mp4"><strong>click here to watch/download the video demo »</strong></a></em>
  </p>
</div>
<br />

This repository contains **Unity Voxel Ecosystem**, an academic project developed from scratch for the *Interação em Ambientes Virtuais* course at **ISEL (Instituto Superior de Engenharia de Lisboa)**.

The primary goal of this project is to build a complex virtual environment that merges procedural voxel generation with intelligent autonomous entities. The project is divided into specific development axes. It was developed in collaboration with Marta Garcia. Marta was responsible for Axis 3 focusing on LLMs, and the vegetation and biomes features in Axis 1. I was responsible for the remaining world generation, the Reinforcement Learning agents in Axis 2, and the final integration of the ecosystem.

> **Note:** More detailed academic documentation (PDF reports) explaining the implementation of each axis of the project can be found in the [`academic-documentation/`](academic-documentation/) folder.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

### Built With

* [![Unity](https://img.shields.io/badge/Unity-100000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/) - Core engine used to build the 3D world.
* [![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)](https://docs.microsoft.com/en-us/dotnet/csharp/) - Programming language for game logic and scripts.
* [![Python](https://img.shields.io/badge/Python-3776AB?style=for-the-badge&logo=python&logoColor=white)](https://www.python.org/) - Used to run the training environment.
* [![PyTorch](https://img.shields.io/badge/PyTorch-EE4C2C?style=for-the-badge&logo=pytorch&logoColor=white)](https://pytorch.org/) - Framework used to train the neural networks.
* [![ML-Agents](https://img.shields.io/badge/ML--Agents-000000?style=for-the-badge&logo=unity&logoColor=white)](https://github.com/Unity-Technologies/ml-agents) - Tool used to train the intelligent animals.
* [![TensorBoard](https://img.shields.io/badge/TensorBoard-FF6F00?style=for-the-badge&logo=tensorflow&logoColor=white)](https://www.tensorflow.org/tensorboard) - Used to view and compare training graphs.
* [![Llama 3.2](https://img.shields.io/badge/Llama_3.2-0466C8?style=for-the-badge&logo=meta&logoColor=white)](https://llama.meta.com/) - Local AI model used for the conversational agent.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

### Features & Key Highlights

#### The Living World (Final Integration)
* **Dynamic Ecosystem**: Merges procedural terrain with Reinforcement Learning agents. 
* **Biome-Specific Spawning**: Animals are dynamically instantiated based on the biome they are in (e.g., foxes and deer in temperate zones, elephants and giraffes in deserts, polar bears in ice biomes).
* **Real-Time Responsiveness**: Agents adapt instantly to the player's actions. Placing or removing blocks, such as creating a cactus trap, immediately causes the animals to adjust their paths to avoid the new obstacles.
* **Invisible Boundaries**: Uses invisible colliders tagged as `Wall` at cave entrances and around vegetation to allow the AI to perceive and avoid complex terrain features without needing retraining.
<div align="center">
  <img src="preview/biomatemperadoprojetovistodefora.png" alt="Temperate Biome Overview" width="800">
  <p align="center"><em>Overview of the procedurally generated temperate biome.</em></p>
  <img src="preview/PRJ_allanimals_and_raysensordisplay.png" alt="All animals and ray sensor display" width="800" style="margin-top: 10px;">
  <p align="center"><em>Showcase of the various animal models integrated into the project along with their debug ray perception sensors used for obstacle avoidance.</em></p>
</div>

#### Axis 1: Procedural Voxel Engine
* **Infinite Terrain Generation**: Creates infinite chunks seamlessly using 3D noise algorithms.
* **Performance Optimization**: Features advanced face culling, dynamic texture atlases, and asynchronous chunk loading to maintain high framerates.
* **Player Interaction**: Includes a robust block placement/removal system with a hotbar, crosshair, and an extensive palette of materials.
<div align="center">


https://github.com/user-attachments/assets/701cb91a-ad53-4940-b542-5640eecf3c4b


  <p align="center"><em>Real-time demonstration of the procedural voxel engine generating chunks and biomes as the player explores.</em></p>
</div>

#### Axis 2: Autonomous Agents
* **Reinforcement Learning**: Animals are trained using Proximal Policy Optimization (PPO) via Unity ML-Agents.
* **Spatial Awareness**: Agents use 3D Ray Perception Sensors to navigate the uneven terrain and avoid physical obstacles fluidly.
* **Decoupled Movement**: The AI only decides intentions (accelerate, turn), while the game engine's physics handle gravity and actual movement, preventing glitches on uneven terrain.
<div align="center">
  <img src="preview/mlagentstrainingarea.png" alt="ML-Agents Training Area" width="800" style="margin-top: 10px;">
  <p align="center"><em>The multi-agent training area consists of several identical arenas running simultaneously to train the same model. This significantly accelerates the learning process because the agents can gather multiple varied experiences concurrently.</em></p>
  <img src="preview/tensorboard.png" alt="TensorBoard Results" width="800" style="margin-top: 10px;">
  <p align="center"><em>TensorBoard metrics showing the training progress, comparing the performance of sparse rewards against reward shaping.</em></p>


https://github.com/user-attachments/assets/65a4d6a8-4b76-4184-bb37-184754a7048e


  <p align="center"><em>Comparison of the final agents' behavior trained with a sparse reward system versus a reward shaping approach.</em></p>
</div>

#### Axis 3: LLM Virtual Agent
* **Conversational AI**: A proof-of-concept integrating a local Llama 3.2 model with game actions. It was kept separate from the final ecosystem due to hardware constraints with the smaller model size.
* **Function Calling**: Translates natural language commands into physical world modifications using sliding window memory and function calling.
<div align="center">


https://github.com/user-attachments/assets/75776819-7f3b-4a1d-a2cb-8dcca057488e


  <p align="center"><em>Proof of concept showing the player interacting with M.A.I.A., the LLM-powered virtual agent, triggering physical changes in the environment via tool calling.</em></p>
</div>

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

<!-- LESSONS LEARNED -->
## Lessons Learned

* **Procedural Generation**: Mastered noise algorithms and complex data structures to build infinite and optimized 3D voxel landscapes from scratch.
* **Reinforcement Learning**: Learned to design effective reward functions and train ML-Agents for smooth autonomous navigation without hardcoded paths.
* **Performance Optimization**: Consolidated core knowledge on mesh building, face culling logic and Unity Coroutines to maintain high rendering frame rates.
* **LLM Tool Calling**: Understood how to map natural language outputs to physical game mechanics using sliding window memory and function calling.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

<!-- GETTING STARTED -->
## Getting Started

Follow these instructions to set up a local copy of the project on your machine.

### Prerequisites

* Unity 3D (version 2022.3 or similar recommended)
* Python (for ML-Agents training capabilities)
* Git

### Installation & Running Locally

1. **Clone the repository**:
   ```sh
   git clone https://github.com/GuilhermeGraca/unity-voxel-ecosystem.git
   ```
2. **Open the project in Unity**:
   * Launch Unity Hub and click on "Open".
   * Select the cloned `unity-voxel-ecosystem` folder.
3. **Run the simulation**:
   * Navigate to `Assets/Scenes/` in the Unity Editor. You can open any of the following scenes to test the different axes of the project:
     * `Project.unity` - The final integrated living world (Axes 1 & 2 combined).
     * `SimpleVoxelWorld.unity` - Just the procedural world generation (Axis 1).
     * `MLAgents_TrainingArea.unity` - The arena used to train the animals (Axis 2).
     * `LLM_Integration.unity` - The interactive spaceship scenario with M.A.I.A. (Axis 3).
   * Press the Play button in the Unity Editor to start the simulation for the selected scene.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

<!-- USAGE -->
## Usage

You can interact with the ecosystem directly in the Unity Editor. As a player, you can move around the procedural world and place or remove blocks. The autonomous agents will detect these changes in real time and adjust their paths to avoid new obstacles or navigate around holes. 

To train new agents or modify existing behaviors, you can use the provided `.yaml` configuration files in conjunction with the ML-Agents command line tools.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

<!-- CONTACT -->
## Contact

Guilherme Graça - [LinkedIn](https://www.linkedin.com/in/guilhermegraca/) - [GitHub](https://github.com/GuilhermeGraca)

Project Link: [https://github.com/GuilhermeGraca/unity-voxel-ecosystem](https://github.com/GuilhermeGraca/unity-voxel-ecosystem)

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

<!-- ACKNOWLEDGMENTS -->
## Acknowledgments

* **ISEL - Instituto Superior de Engenharia de Lisboa**: For providing the academic environment and resources necessary to develop this project.
* **Professor Diogo Cabral**: For the guidance and support throughout the *Interação em Ambientes Virtuais* course.
* **Marta Garcia**: For the excellent collaboration and development of the LLM systems and biome vegetation.

### Third-Party Assets
* [**Modular Sci-Fi Corridor**](https://assetstore.unity.com/) (Unity Asset Store) - Used for the claustrophobic spaceship interior in the Axis 3 LLM simulation.
* [**Cozy Voxel Skybox Free by VoxelNest**](https://assetstore.unity.com/) (Unity Asset Store) - Used for the immersive voxel-style skyboxes in the living world.
* **VoxBox / Voxel Animals** - Imported 3D models used to bring life to the different biomes (Fox, Deer, Dog, Giraffe, Elephant, Cheetah, Rabbit, Cat, Bear).
* [**Unity Starter Assets**](https://assetstore.unity.com/) - Used as the foundation for the player's first-person movement and physics interaction.

<p align="right">(<a href="#readme-top">back to top</a>)</p>
