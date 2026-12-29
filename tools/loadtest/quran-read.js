// k6 load test for the Quran read endpoints (public, no login).
//   k6 run -e BASE_URL=https://api.example.com tools/loadtest/quran-read.js
// Run it against a staging copy with real data, never against production by surprise.
// The search limiter (30/min per IP) and the identity limiter will answer 429 if one machine sends too much;
// that is correct behaviour and is excluded from the error rate below.
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '1m', target: 50 },
    { duration: '3m', target: 200 },
    { duration: '1m', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<300', 'p(99)<800'],
  },
};

const base = __ENV.BASE_URL || 'http://localhost:5000';
http.setResponseCallback(http.expectedStatuses(200, 429));

export default function () {
  const surah = 1 + Math.floor(Math.random() * 114);
  const list = http.get(`${base}/api/v1/quran/surahs`);
  check(list, { 'surah list 200': (r) => r.status === 200 });

  const one = http.get(`${base}/api/v1/quran/surahs/${surah}`);
  check(one, { 'surah 200': (r) => r.status === 200 });

  const verse = http.get(`${base}/api/v1/quran/surahs/1/verses/${1 + Math.floor(Math.random() * 7)}`);
  check(verse, { 'verse 200': (r) => r.status === 200 });

  sleep(1);
}
