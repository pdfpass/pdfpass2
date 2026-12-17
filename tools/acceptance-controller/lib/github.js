export class GitHubClient {
  constructor(token, repository, fetchImpl = fetch) {
    this.token = token;
    this.repository = repository;
    this.fetch = fetchImpl;
  }

  async request(path, options = {}) {
    const response = await this.fetch(`https://api.github.com${path}`, {
      ...options,
      headers: {
        accept: "application/vnd.github+json",
        authorization: `Bearer ${this.token}`,
        "x-github-api-version": "2026-03-10",
        ...options.headers
      }
    });
    let body = null;
    const text = await response.text();
    if (text) {
      try { body = JSON.parse(text); } catch { body = { message: text }; }
    }
    if (!response.ok) {
      const error = new Error(`GitHub ${options.method || "GET"} ${path}: ${response.status} ${body?.message || "request failed"}`);
      error.status = response.status;
      throw error;
    }
    return body;
  }

  repoPath(suffix) {
    return `/repos/${this.repository}${suffix}`;
  }

  async issue(issue) {
    return this.request(this.repoPath(`/issues/${issue}`));
  }

  async issueComments(issue) {
    const comments = [];
    for (let page = 1; ; page++) {
      const batch = await this.request(this.repoPath(`/issues/${issue}/comments?per_page=100&page=${page}`));
      comments.push(...batch);
      if (batch.length < 100) return comments;
    }
  }

  async pull(pr) {
    return this.request(this.repoPath(`/pulls/${pr}`));
  }

  async pullFiles(pr) {
    const files = [];
    for (let page = 1; ; page++) {
      const batch = await this.request(this.repoPath(`/pulls/${pr}/files?per_page=100&page=${page}`));
      files.push(...batch);
      if (batch.length < 100) return files;
    }
  }

  async commit(sha) {
    return this.request(this.repoPath(`/commits/${sha}`));
  }

  async ref(ref) {
    return this.request(this.repoPath(`/git/ref/heads/${ref}`));
  }

  async checkRuns(sha) {
    const runs = [];
    for (let page = 1; ; page++) {
      const batch = await this.request(this.repoPath(`/commits/${sha}/check-runs?per_page=100&page=${page}`));
      runs.push(...batch.check_runs);
      if (runs.length >= batch.total_count || batch.check_runs.length < 100) return runs;
    }
  }

  async rulesets() {
    return this.request(this.repoPath("/rulesets?includes_parents=true"));
  }

  async ruleset(id) {
    return this.request(this.repoPath(`/rulesets/${id}`));
  }

  async app() {
    return this.request("/app");
  }

  async createCheck({ headSha, conclusion, detailsUrl, output }) {
    return this.request(this.repoPath("/check-runs"), {
      method: "POST",
      body: JSON.stringify({
        name: "Acceptance Gate",
        head_sha: headSha,
        status: "completed",
        conclusion,
        details_url: detailsUrl,
        output
      })
    });
  }

  async updateCheck(checkRunId, { conclusion, detailsUrl, output }) {
    return this.request(this.repoPath(`/check-runs/${checkRunId}`), {
      method: "PATCH",
      body: JSON.stringify({ status: "completed", conclusion, details_url: detailsUrl, output })
    });
  }

  async updateIssueComment(commentId, body) {
    return this.request(this.repoPath(`/issues/comments/${commentId}`), {
      method: "PATCH",
      body: JSON.stringify({ body })
    });
  }

  async createIssueComment(issue, body) {
    return this.request(this.repoPath(`/issues/${issue}/comments`), {
      method: "POST",
      body: JSON.stringify({ body })
    });
  }

  async merge(pr, headSha) {
    return this.request(this.repoPath(`/pulls/${pr}/merge`), {
      method: "PUT",
      body: JSON.stringify({ merge_method: "merge", sha: headSha })
    });
  }

  async workflowRuns(workflow, event, branch) {
    return this.request(this.repoPath(`/actions/workflows/${workflow}/runs?event=${event}&branch=${branch}&per_page=100`));
  }
}
