#!/usr/bin/env python3
"""Tạo phiên bộ nhớ AI trên máy cục bộ; KHÔNG tự commit hoặc gửi dữ liệu."""
import argparse
import json
import re
import uuid
from datetime import datetime
from pathlib import Path
from zoneinfo import ZoneInfo

MEMORY_ROOT = Path(__file__).resolve().parents[1]
TIMEZONE = ZoneInfo("Asia/Ho_Chi_Minh")
SOURCES = ("chatgpt", "codex", "other", "manual")


def new_session(source: str, title: str, author: str) -> Path:
    now = datetime.now(TIMEZONE)
    session_id = f"{now:%Y%m%dT%H%M%S}-{uuid.uuid4().hex[:8]}"
    directory = MEMORY_ROOT / "conversations" / now.strftime("%Y/%m/%d") / session_id
    directory.mkdir(parents=True, exist_ok=False)
    relative_summary = directory.relative_to(MEMORY_ROOT).as_posix() + "/summary.md"
    safe_title = re.sub(r"\s+", " ", title).strip()[:120] or "Chưa đặt tiêu đề"
    metadata = {
        "schema_version": "1.0", "session_id": session_id, "project_id": "zimbo-exe",
        "started_at": now.isoformat(timespec="seconds"), "source": source,
        "author": author, "branch": "feature/ai-project-memory",
        "summary_path": relative_summary, "message_log_included": False,
        "attachments": [], "status": "draft"
    }
    (directory / "metadata.json").write_text(
        json.dumps(metadata, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    (directory / "summary.md").write_text(
        f"# Phiên {session_id} — {safe_title}\n\n"
        f"- Thời điểm: {metadata['started_at']}\n"
        f"- AI: {source}\n- Người ghi: {author}\n"
        "- Trạng thái: NHÁP — CHƯA TEST, CHƯA COMMIT\n\n"
        "## Yêu cầu\n\n<Điền yêu cầu thật>\n\n"
        "## Đã thực hiện\n\n<Chỉ ghi việc có bằng chứng>\n\n"
        "## Quyết định / kiểm thử\n\n<Trạng thái và nguồn>\n\n"
        "## Tài nguyên / việc tiếp theo\n\n<Đường dẫn thật và việc còn mở>\n",
        encoding="utf-8"
    )
    return directory


def main() -> None:
    parser = argparse.ArgumentParser(description="Tạo phiên bộ nhớ AI Zimbo.exe (chỉ local)")
    sub = parser.add_subparsers(dest="command", required=True)
    create = sub.add_parser("new", help="Tạo metadata.json và summary.md theo ngày")
    create.add_argument("--source", choices=SOURCES, required=True)
    create.add_argument("--title", required=True)
    create.add_argument("--author", default="unidentified", help="Mã người được phép chia sẻ")
    args = parser.parse_args()
    if args.command == "new":
        print(new_session(args.source, args.title, args.author))
        print("Chưa commit/push. Hãy kiểm nội dung và xin phép trước khi chia sẻ.")


if __name__ == "__main__":
    main()
