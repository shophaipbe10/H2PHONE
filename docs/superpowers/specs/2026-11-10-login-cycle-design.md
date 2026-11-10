# Login cycle design

The workflow cycle offers Login beside Reg and No Reg. Login selects Gmail or Phone. The device run dialog shows a source date and percentage (default 50) only for workflows in the AUTO LOGIN folder. On execution, each configured link randomly selects the requested percentage of its matching accounts from that date. A successful node marked Tăng hoạt động increments that account's activity count in its source day's statistics.

Approach: reuse existing workflow and daily link statistics storage, with a separate login selection path that does not consume Reg or No Reg quotas. Login uses the configured child workflow for each account. Selection is shared across devices in one run request.
