# Unity Voxel Ecosystem

![Unity Voxel Ecosystem](preview/hero-image.png) *(Note: Replace with your best screenshot)*

A procedural voxel-based living world built in Unity, integrating custom procedural generation and autonomous agents trained with Reinforcement Learning (ML-Agents).

This repository contains the source code for a multi-phase project focused on creating a performant, dynamic, and interactive 3D ecosystem.

## 🌟 Key Features

### 1. Procedural World Generation
*   **Infinite Voxel Engine**: Dynamic chunk-based loading system (96 blocks high) for a seamless infinite world.
*   **Biome Diversity**: Generates Temperate, Desert, and Ice biomes using Perlin Noise and Fractal Brownian Motion (FBm).
*   **Underground Exploration**: Complex cave networks generated via 3D Perlin Noise and "Worms", featuring depth-based stochastic ore distribution.
*   **Highly Optimized**: Implements Face Culling (Internal and Cross-Chunk), dynamic Texture Atlasing, and asynchronous generation using Coroutines to maintain high frame rates.

### 2. Autonomous Agents (ML-Agents)
*   **Reinforcement Learning**: Animals trained using the Proximal Policy Optimization (PPO) algorithm.
*   **Dynamic Navigation**: Agents use 3D Ray Perception Sensors to navigate the procedural terrain, actively avoiding obstacles (Cacti/Walls) and holes in the terrain.
*   **Continuous Actions**: Realistic, non-robotic movement using continuous acceleration and rotation.
*   **Reward Shaping**: Custom reward functions that encourage forward exploration and penalize excessive rotation to prevent getting stuck.

### 3. LLM Virtual Agent Integration
*   **Conversational AI (M.A.I.A.)**: Integration with a local LLM (Llama 3.2:3b) to drive a passive-aggressive ship AI.
*   **Tool Calling**: The AI interprets player intent and physically interacts with the 3D world (triggering alarms, dispensing rations).
*   **Sliding Window Memory**: Efficient FIFO memory management to maintain conversational context without overloading local hardware.

## 🖼️ Media & Previews

### World Generation
![Procedural Terrain](preview/terrain.png) *(Note: Add your screenshot here)*

### ML-Agents Training (TensorBoard)
![TensorBoard Training Graphs](preview/tensorboard.png) *(Note: Add the TensorBoard print here)*
*Demonstration of the agent's convergence using Reward Shaping vs Sparse Rewards.*

### The Living Ecosystem
![Living World](preview/animals.png) *(Note: Add the training area or final animals print here)*

## 🛠️ Technologies Used
*   **Engine**: Unity 3D
*   **Language**: C#
*   **AI/ML**: Unity ML-Agents, Python, PyTorch, TensorBoard
*   **LLM**: Llama 3.2:3b (Local Inference)

## 🚀 How to Run

1. Clone the repository.
2. Open the project in Unity.
3. Open the `MainScene`.
4. Press **Play** to explore the procedurally generated world and observe the autonomous agents.

---
*Developed as part of the "Interação em Ambientes Virtuais" course at ISEL (Instituto Superior de Engenharia de Lisboa).*
