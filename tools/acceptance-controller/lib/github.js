import { insist } from "./evidence.js";

export class GitHubClient {
  constructor(token, repository) {
    this.token = token;
    this.repository = repository;
  }
  async api(path, method = "GET", body) {
    const res = await fetch(`https://api.github.com${path}`, {
      method,
      redirect: "error",
      headers: {
        authorization: `Bearer ${this.token}`,
        accept: "application/vnd.github+json",
        "x-github-api-version": "2026-03-10",
      },
      body: body && JSON.stringify(body),
    });
    insist(res.ok, `GitHub ${method} request failed (${res.status})`);
    return res.json();
  }
  repo(path, ...args) {
    return this.api(`/repos/${this.repository}${path}`, ...args);
  }
  async pages(path, key) {
    const result = [];
    for (let page = 1; ; page++) {
      const obj = await this.repo(`${path}${path.includes("?") ? "&" : "?"}per_page=100&page=${page}`);
      const rows = key ? obj[key] : obj;
      insist(Array.isArray(rows), "incomplete API listing");
      result.push(...rows);
      if (rows.length < 100) {
        insist(!key || obj.total_count === result.length, "truncated API listing");
        return result;
      }
    }
  }
  issue(n) {
    return this.repo(`/issues/${n}`);
  }
  comments(n) {
    return this.pages(`/issues/${n}/comments`);
  }
  pull(n) {
    return this.repo(`/pulls/${n}`);
  }
  branchPrs(branch) {
    return this.pages(
      `/pulls?state=all&head=${encodeURIComponent(this.repository.split("/")[0] + ":" + branch)}`,
    );
  }
  files(n) {
    return this.pages(`/pulls/${n}/files`);
  }
  commits(n) {
    return this.pages(`/pulls/${n}/commits`);
  }
  async closing(n) {
    const [owner, name] = this.repository.split("/");
    const r = await this.api("/graphql", "POST", {
      query:
        "query($owner:String!,$name:String!,$n:Int!){repository(owner:$owner,name:$name){pullRequest(number:$n){closingIssuesReferences(first:1){totalCount}}}}",
      variables: { owner, name, n },
    });
    insist(!r.errors, "closing links unavailable");
    return r.data.repository.pullRequest.closingIssuesReferences.totalCount;
  }
  commit(sha) {
    return this.repo(`/commits/${sha}`);
  }
  async main() {
    return (await this.repo("/git/ref/heads/main")).object.sha;
  }
  checks(sha) {
    return this.pages(`/commits/${sha}/check-runs?filter=latest`, "check_runs");
  }
  rules() {
    return this.pages("/rules/branches/main");
  }
  ruleset(id) {
    return this.repo(`/rulesets/${id}`);
  }
  versions(id) {
    return this.pages(`/rulesets/${id}/history`);
  }
  runs(sha) {
    return this.pages(
      `/actions/workflows/verification.yml/runs?event=push&branch=main&head_sha=${sha}`,
      "workflow_runs",
    );
  }
  prRuns(sha, branch) {
    return this.pages(
      `/actions/workflows/verification.yml/runs?event=pull_request&branch=${encodeURIComponent(branch)}&head_sha=${sha}`,
      "workflow_runs",
    );
  }
  jobs(run) {
    return this.pages(`/actions/runs/${run.id}/attempts/${run.run_attempt}/jobs`, "jobs");
  }
  gate(head_sha, external_id) {
    return this.repo("/check-runs", "POST", {
      name: "Acceptance Gate",
      head_sha,
      external_id,
      status: "in_progress",
    });
  }
  finish(id, conclusion) {
    return this.repo(`/check-runs/${id}`, "PATCH", {
      status: "completed",
      conclusion,
      output: {
        title: "Acceptance Gate",
        summary:
          conclusion === "success"
            ? "Independent evidence validated"
            : "Stopped; reconcile before further action",
      },
    });
  }
  note(issue, body) {
    return this.repo(`/issues/${issue}/comments`, "POST", { body });
  }
  edit(id, body) {
    return this.repo(`/issues/comments/${id}`, "PATCH", { body });
  }
  merge(pr, sha) {
    return this.repo(`/pulls/${pr}/merge`, "PUT", {
      merge_method: "merge",
      sha,
      commit_title: `Integrate verified PR #${pr}`,
      commit_message: "Protected integration",
    });
  }
}
