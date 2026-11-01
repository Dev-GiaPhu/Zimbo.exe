#!/usr/bin/env python3
"""Kiểm tra cấu trúc bộ nhớ và bản ghi phiên (chỉ đọc)."""
import json
import sys
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = [
    "AGENTS.md", "README.md", "MEMORY_INDEX.md", "SOURCE_OF_TRUTH.md",
    "project.json", "memory/PROJECT_CONTEXT.md", "memory/STATUS.md",
    "memory/DECISIONS.md", "memory/OPEN_QUESTIONS.md", "memory/TASKS.md",
    "docs/QUICK_START.md", "docs/SYNC_PROTOCOL.md",
    "docs/CREATE_FOR_NEW_PROJECT.md", "handoffs/TEAM_HANDOFF.md",
    "handoffs/ZIMBO_NEW_CHAT_PROMPT.md", "templates/SESSION_SUMMARY.md",
    "templates/SESSION_METADATA.json", "templates/MESSAGES.jsonl",
    "templates/DECISION_RECORD.md", "templates/ARTIFACT_MANIFEST.json",
    "conversations/README.md", "artifacts/README.md"
]


def validate() -> list[str]:
    errors = []
    for path in REQUIRED:
        if not (ROOT / path).is_file():
            errors.append(f"Thiếu file: {path}")
    cfg = ROOT / "project.json"
    if cfg.exists():
        try:
            project = json.loads(cfg.read_text(encoding="utf-8"))
            if project.get("project_id") != "zimbo-exe":
                errors.append("project.json: project_id không khớp")
            if project.get("memory_branch") != "feature/ai-project-memory":
                errors.append("project.json: memory_branch sai")
        except (ValueError, OSError) as exc:
            errors.append(f"project.json: {exc}")
    sessions = ROOT / "conversations"
    for metadata_path in sessions.glob("*/*/*/*/metadata.json"):
        try:
            meta = json.loads(metadata_path.read_text(encoding="utf-8"))
            folder = metadata_path.parent
            if meta.get("session_id") != folder.name:
                errors.append(f"Session ID không khớp: {metadata_path}")
            if meta.get("project_id") != "zimbo-exe":
                errors.append(f"project_id sai: {metadata_path}")
            when = datetime.fromisoformat(meta["started_at"])
            if when.tzinfo is None or when.utcoffset() is None:
                errors.append(f"Thiếu timezone: {metadata_path}")
            if folder.parent.parent.parent.name != str(when.year):
                errors.append(f"Năm không khớp: {metadata_path}")
            if folder.parent.parent.name != f"{when.month:02d}" or folder.parent.name != f"{when.day:02d}":
                errors.append(f"Tháng/ngày không khớp: {metadata_path}")
            if meta.get("summary_path") != (folder / "summary.md").relative_to(ROOT).as_posix():
                errors.append(f"summary_path sai: {metadata_path}")
            if not (folder / "summary.md").is_file():
                errors.append(f"Thiếu summary.md: {folder}")
            log = folder / "messages.jsonl"
            if log.exists():
                for line_no, line in enumerate(log.read_text(encoding="utf-8").splitlines(), 1):
                    if not line.strip():
                        continue
                    try:
                        record = json.loads(line)
                        if not isinstance(record, dict) or not all(k in record for k in ("timestamp", "role", "content")):
                            errors.append(f"JSONL thiếu trường: {log}:{line_no}")
                    except ValueError:
                        errors.append(f"JSONL không hợp lệ: {log}:{line_no}")
        except (ValueError, KeyError, OSError) as exc:
            errors.append(f"Phiên không hợp lệ {metadata_path}: {exc}")
    return errors


if __name__ == "__main__":
    faults = validate()
    if faults:
        print("\n".join("LỖI: " + error for error in faults))
        sys.exit(1)
    print("OK — Đủ file cốt lõi và metadata phiên hợp lệ (không kiểm chứng nội dung GDD/Unity)")
