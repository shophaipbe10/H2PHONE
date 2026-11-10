# Login Cycle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Run a random percentage of saved accounts per link through Login workflows and count successful activity nodes.

**Architecture:** The run dialog sends the chosen date and percent. The cycle reads historical link statistics for Login and dispatches accounts to saved workflows. A node success callback updates the source statistic.

**Tech Stack:** React, Ant Design, TypeScript, C#/.NET.

**Spec:** `docs/superpowers/specs/2026-11-10-login-cycle-design.md`

## Tasks

- [x] Add Login configuration and activity node fields to frontend and backend models.
- [x] Add conditional date and percentage fields to the device run dialog and payload.
- [x] Add backend account selection and Login execution by link and account type.
- [x] Update the historical activity count when a marked node succeeds.
- [x] Build and verify frontend and backend.
