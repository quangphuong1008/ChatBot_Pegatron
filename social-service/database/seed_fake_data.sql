-- Fake seed data for social_service
-- Each table has at most 10 rows.
-- Safe to re-run: script deletes old seeded data first.

USE social_service;

SET FOREIGN_KEY_CHECKS = 0;

DELETE FROM quality_results;
DELETE FROM quality_job_runs;
DELETE FROM quality_jobs;
DELETE FROM messages;
DELETE FROM leads;
DELETE FROM conversations;
DELETE FROM media_library;
DELETE FROM customers;
DELETE FROM fanpages;
DELETE FROM quality_settings;
DELETE FROM core_sso_tickets;
DELETE FROM core_users;

SET FOREIGN_KEY_CHECKS = 1;

-- fanpages (2)
INSERT INTO fanpages (
  id, name, channel, page_id, access_token, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at
) VALUES
('11111111-1111-1111-1111-111111111111', 'Sakura Beauty', 'messenger', 'fb_page_1001', 'EAAG_FAKE_TOKEN_1001', 1, 30, '', NOW(), NOW()),
('22222222-2222-2222-2222-222222222222', 'An Nhi Wellness', 'zalo', 'zalo_oa_2001', 'ZALO_FAKE_TOKEN_2001', 1, 20, '0909123456', NOW(), NOW());

-- customers (8)
INSERT INTO customers (
  id, psid, zalo_id, fanpage_id, name, phone, avatar_url, funnel_stage, lead_score, notes, last_seen_at, created_at
) VALUES
('10000000-0000-0000-0000-000000000001', 'psid_001', '', '11111111-1111-1111-1111-111111111111', 'Nguyen Ha Linh', '0901000001', 'https://example.com/a1.jpg', 'hot', 82, 'Quan tam combo tri nam', NOW(), NOW()),
('10000000-0000-0000-0000-000000000002', 'psid_002', '', '11111111-1111-1111-1111-111111111111', 'Tran Bao Nhi', '0901000002', 'https://example.com/a2.jpg', 'warm', 65, 'Da xin bang gia', NOW(), NOW()),
('10000000-0000-0000-0000-000000000003', 'psid_003', '', '11111111-1111-1111-1111-111111111111', 'Le Minh Anh', '0901000003', 'https://example.com/a3.jpg', 'cold', 35, 'Hoi ve cong dung san pham', NOW(), NOW()),
('10000000-0000-0000-0000-000000000004', 'psid_004', '', '11111111-1111-1111-1111-111111111111', 'Pham Quynh', '0901000004', 'https://example.com/a4.jpg', 'customer', 90, 'Da mua lieu trinh 3 thang', NOW(), NOW()),
('10000000-0000-0000-0000-000000000005', '', 'zalo_001', '22222222-2222-2222-2222-222222222222', 'Vo Gia Huy', '0902000001', 'https://example.com/z1.jpg', 'warm', 60, 'Can tu van theo da nhay cam', NOW(), NOW()),
('10000000-0000-0000-0000-000000000006', '', 'zalo_002', '22222222-2222-2222-2222-222222222222', 'Dang Nhat Linh', '0902000002', 'https://example.com/z2.jpg', 'hot', 80, 'Muon dat lich soi da', NOW(), NOW()),
('10000000-0000-0000-0000-000000000007', '', 'zalo_003', '22222222-2222-2222-2222-222222222222', 'Hoang Bao Chau', '0902000003', 'https://example.com/z3.jpg', 'cold', 25, 'Moi inbox lan dau', NOW(), NOW()),
('10000000-0000-0000-0000-000000000008', '', 'zalo_004', '22222222-2222-2222-2222-222222222222', 'Bui Duc Tuan', '0902000004', 'https://example.com/z4.jpg', 'customer', 88, 'Khach cu quay lai', NOW(), NOW());

-- conversations (8)
INSERT INTO conversations (
  id, customer_id, fanpage_id, channel, status, admin_active, started_at, updated_at
) VALUES
('20000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111111', 'messenger', 'active', 0, NOW(), NOW()),
('20000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111111', 'messenger', 'admin', 1, NOW(), NOW()),
('20000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000003', '11111111-1111-1111-1111-111111111111', 'messenger', 'closed', 0, NOW(), NOW()),
('20000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000004', '11111111-1111-1111-1111-111111111111', 'messenger', 'active', 0, NOW(), NOW()),
('20000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000005', '22222222-2222-2222-2222-222222222222', 'zalo', 'active', 0, NOW(), NOW()),
('20000000-0000-0000-0000-000000000006', '10000000-0000-0000-0000-000000000006', '22222222-2222-2222-2222-222222222222', 'zalo', 'admin', 1, NOW(), NOW()),
('20000000-0000-0000-0000-000000000007', '10000000-0000-0000-0000-000000000007', '22222222-2222-2222-2222-222222222222', 'zalo', 'closed', 0, NOW(), NOW()),
('20000000-0000-0000-0000-000000000008', '10000000-0000-0000-0000-000000000008', '22222222-2222-2222-2222-222222222222', 'zalo', 'active', 0, NOW(), NOW());

-- messages (10)
INSERT INTO messages (
  id, conversation_id, role, type, content, media_url, sent_at
) VALUES
('30000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', 'user', 'text', 'Cho minh xin gia combo tri nam', NULL, NOW() - INTERVAL 2 HOUR),
('30000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000001', 'bot', 'text', 'Da gui bang gia va uu dai hom nay cho ban.', NULL, NOW() - INTERVAL 119 MINUTE),
('30000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000002', 'user', 'text', 'Mua 2 hop thi giam bao nhieu?', NULL, NOW() - INTERVAL 90 MINUTE),
('30000000-0000-0000-0000-000000000004', '20000000-0000-0000-0000-000000000002', 'admin', 'text', 'Admin da tiep nhan va se goi lai trong 10 phut.', NULL, NOW() - INTERVAL 80 MINUTE),
('30000000-0000-0000-0000-000000000005', '20000000-0000-0000-0000-000000000003', 'user', 'text', 'San pham co dung cho da nhay cam khong?', NULL, NOW() - INTERVAL 70 MINUTE),
('30000000-0000-0000-0000-000000000006', '20000000-0000-0000-0000-000000000004', 'bot', 'text', 'Ban co the test patch 24h truoc khi dung.', NULL, NOW() - INTERVAL 60 MINUTE),
('30000000-0000-0000-0000-000000000007', '20000000-0000-0000-0000-000000000005', 'user', 'text', 'Toi can dat lich soi da', NULL, NOW() - INTERVAL 50 MINUTE),
('30000000-0000-0000-0000-000000000008', '20000000-0000-0000-0000-000000000006', 'bot', 'text', 'Da ghi nhan, ben minh se lien he xac nhan lich.', NULL, NOW() - INTERVAL 45 MINUTE),
('30000000-0000-0000-0000-000000000009', '20000000-0000-0000-0000-000000000007', 'user', 'text', 'Mau 17 tuoi dung duoc khong?', NULL, NOW() - INTERVAL 30 MINUTE),
('30000000-0000-0000-0000-000000000010', '20000000-0000-0000-0000-000000000008', 'bot', 'text', 'Ban de lai SDT de duoc tu van chi tiet nhe.', NULL, NOW() - INTERVAL 20 MINUTE);

-- leads (6)
INSERT INTO leads (
  id, customer_id, fanpage_id, conversation_id, phone, status, note, detected_at, updated_at
) VALUES
('40000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111111', '20000000-0000-0000-0000-000000000001', '0901000001', 'pending', 'Can tu van lieu trinh 2 thang', NOW() - INTERVAL 2 HOUR, NOW()),
('40000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111111', '20000000-0000-0000-0000-000000000002', '0901000002', 'contacted', 'Admin da goi, cho phan hoi', NOW() - INTERVAL 90 MINUTE, NOW()),
('40000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000004', '11111111-1111-1111-1111-111111111111', '20000000-0000-0000-0000-000000000004', '0901000004', 'converted', 'Da chot combo cao cap', NOW() - INTERVAL 70 MINUTE, NOW()),
('40000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000005', '22222222-2222-2222-2222-222222222222', '20000000-0000-0000-0000-000000000005', '0902000001', 'pending', 'Cho xep lich soi da', NOW() - INTERVAL 55 MINUTE, NOW()),
('40000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000006', '22222222-2222-2222-2222-222222222222', '20000000-0000-0000-0000-000000000006', '0902000002', 'contacted', 'Da gui gia qua Zalo', NOW() - INTERVAL 45 MINUTE, NOW()),
('40000000-0000-0000-0000-000000000006', '10000000-0000-0000-0000-000000000008', '22222222-2222-2222-2222-222222222222', '20000000-0000-0000-0000-000000000008', '0902000004', 'lost', 'Khach chua co nhu cau', NOW() - INTERVAL 30 MINUTE, NOW());

-- media_library (6)
INSERT INTO media_library (
  id, fanpage_id, name, category, url, mime_type, tags, created_at
) VALUES
('50000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111111', 'Before After 01', 'feedback', 'https://example.com/media/before-after-01.jpg', 'image/jpeg', JSON_ARRAY('feedback','skin'), NOW()),
('50000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111111', 'Bang Gia Q2', 'price_card', 'https://example.com/media/price-q2.png', 'image/png', JSON_ARRAY('price','promo'), NOW()),
('50000000-0000-0000-0000-000000000003', '11111111-1111-1111-1111-111111111111', 'Serum A', 'product', 'https://example.com/media/serum-a.jpg', 'image/jpeg', JSON_ARRAY('product','serum'), NOW()),
('50000000-0000-0000-0000-000000000004', '22222222-2222-2222-2222-222222222222', 'Chung Nhan Co So', 'certificate', 'https://example.com/media/certificate.jpg', 'image/jpeg', JSON_ARRAY('certificate'), NOW()),
('50000000-0000-0000-0000-000000000005', '22222222-2222-2222-2222-222222222222', 'Combo Tri Mun', 'product', 'https://example.com/media/combo-tri-mun.jpg', 'image/jpeg', JSON_ARRAY('product','combo'), NOW()),
('50000000-0000-0000-0000-000000000006', '22222222-2222-2222-2222-222222222222', 'Feedback 5 Sao', 'feedback', 'https://example.com/media/review-5star.png', 'image/png', JSON_ARRAY('feedback','review'), NOW());

-- quality_jobs (4)
INSERT INTO quality_jobs (
  id, fanpage_id, name, job_type, rules_content, rules_config, skip_conditions,
  ai_provider, ai_model, schedule_type, schedule_cron, output_config, active,
  last_run_at, last_run_status, created_at, updated_at
) VALUES
('60000000-0000-0000-0000-000000000001', '', 'QC Daily All', 'qc_analysis',
 'Check politeness, avoid false promise, include CTA.',
 '[]', '', 'claude', 'claude-sonnet-4-6', 'cron', '0 9 * * *',
 '[{"type":"telegram","enabled":true}]', 1, NOW() - INTERVAL 1 DAY, 'success', NOW(), NOW()),
('60000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111111', 'Lead Intent Classifier', 'classification',
 '', '[{"name":"buy_intent","condition":"contains_price_or_booking"}]', '',
 'claude', 'claude-sonnet-4-6', 'manual', '', '[]', 1, NOW() - INTERVAL 3 HOUR, 'success', NOW(), NOW()),
('60000000-0000-0000-0000-000000000003', '22222222-2222-2222-2222-222222222222', 'Bot Performance Zalo', 'bot_performance',
 '', '[]', '', 'claude', 'claude-sonnet-4-6', 'cron', '0 */6 * * *',
 '[]', 1, NOW() - INTERVAL 6 HOUR, 'success', NOW(), NOW()),
('60000000-0000-0000-0000-000000000004', '', 'Night QC', 'qc_analysis',
 'Night shift quality audit.', '[]', '', 'claude', 'claude-sonnet-4-6',
 'cron', '30 22 * * *', '[]', 0, NOW() - INTERVAL 2 DAY, 'error', NOW(), NOW());

-- quality_job_runs (5)
INSERT INTO quality_job_runs (
  id, job_id, status, triggered_by, started_at, finished_at, summary, error_message, created_at
) VALUES
('70000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000001', 'success', 'scheduler',
 NOW() - INTERVAL 1 DAY, NOW() - INTERVAL 1 DAY + INTERVAL 8 MINUTE, '{"total":20,"pass":16,"fail":4}', '', NOW() - INTERVAL 1 DAY),
('70000000-0000-0000-0000-000000000002', '60000000-0000-0000-0000-000000000002', 'success', 'manual',
 NOW() - INTERVAL 3 HOUR, NOW() - INTERVAL 3 HOUR + INTERVAL 3 MINUTE, '{"total":8,"tagged":8}', '', NOW() - INTERVAL 3 HOUR),
('70000000-0000-0000-0000-000000000003', '60000000-0000-0000-0000-000000000003', 'success', 'scheduler',
 NOW() - INTERVAL 6 HOUR, NOW() - INTERVAL 6 HOUR + INTERVAL 4 MINUTE, '{"total":12,"ok":10,"warn":2}', '', NOW() - INTERVAL 6 HOUR),
('70000000-0000-0000-0000-000000000004', '60000000-0000-0000-0000-000000000004', 'error', 'scheduler',
 NOW() - INTERVAL 2 DAY, NOW() - INTERVAL 2 DAY + INTERVAL 1 MINUTE, '{"total":0}', 'Model timeout', NOW() - INTERVAL 2 DAY),
('70000000-0000-0000-0000-000000000005', '60000000-0000-0000-0000-000000000001', 'running', 'manual',
 NOW() - INTERVAL 5 MINUTE, NULL, '{"total":5,"processed":2}', '', NOW() - INTERVAL 5 MINUTE);

-- quality_results (10)
INSERT INTO quality_results (
  id, job_run_id, conversation_id, result_type, verdict, score, rule_name,
  evidence, explanation, suggestion, detail, ai_raw_response, created_at
) VALUES
('80000000-0000-0000-0000-000000000001', '70000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001',
 'conversation_evaluation', 'PASS', 92, 'ToneAndClarity', 'Bot gave clear price info', 'Good response quality', 'Keep template', '{"confidence":0.93}', '{"raw":"ok"}', NOW() - INTERVAL 1 DAY),
('80000000-0000-0000-0000-000000000002', '70000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000002',
 'qc_violation', 'CAN_CAI_THIEN', 70, 'OverPromise', 'Message hinted guaranteed result', 'Should avoid absolute claims', 'Use disclaimer', '{"confidence":0.79}', '{"raw":"warn"}', NOW() - INTERVAL 1 DAY),
('80000000-0000-0000-0000-000000000003', '70000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000003',
 'conversation_evaluation', 'FAIL', 52, 'ResponseDelay', 'Late response > 15m', 'Slow response', 'Add priority queue', '{"confidence":0.81}', '{"raw":"fail"}', NOW() - INTERVAL 1 DAY),
('80000000-0000-0000-0000-000000000004', '70000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000004',
 'classification_tag', 'PASS', 88, 'LeadIntent', 'Asks for treatment package', 'Classified as buy_intent', 'Escalate to admin', '{"tag":"buy_intent"}', '{"raw":"intent"}', NOW() - INTERVAL 3 HOUR),
('80000000-0000-0000-0000-000000000005', '70000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000005',
 'classification_tag', 'PASS', 84, 'LeadIntent', 'Asks for booking', 'Classified as booking_intent', 'Offer calendar slots', '{"tag":"booking_intent"}', '{"raw":"intent"}', NOW() - INTERVAL 3 HOUR),
('80000000-0000-0000-0000-000000000006', '70000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000006',
 'bot_score', 'PASS', 90, 'BotPerformance', 'Good context tracking', 'Answer relevance high', 'Maintain prompt', '{"metric":"relevance"}', '{"raw":"good"}', NOW() - INTERVAL 6 HOUR),
('80000000-0000-0000-0000-000000000007', '70000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000007',
 'bot_score', 'CAN_CAI_THIEN', 74, 'BotPerformance', 'Missed one user intent', 'Need better follow-up question', 'Add fallback branch', '{"metric":"intent_recall"}', '{"raw":"medium"}', NOW() - INTERVAL 6 HOUR),
('80000000-0000-0000-0000-000000000008', '70000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000008',
 'conversation_evaluation', 'PASS', 86, 'ClosingCTA', 'Included clear CTA', 'Healthy conversion style', 'Keep CTA variant A', '{"confidence":0.88}', '{"raw":"pass"}', NOW() - INTERVAL 6 HOUR),
('80000000-0000-0000-0000-000000000009', '70000000-0000-0000-0000-000000000004', '20000000-0000-0000-0000-000000000001',
 'qc_violation', 'NGHIEM_TRONG', 40, 'MedicalClaim', 'Claimed guaranteed cure', 'Regulatory risk', 'Block template immediately', '{"risk":"high"}', '{"raw":"critical"}', NOW() - INTERVAL 2 DAY),
('80000000-0000-0000-0000-000000000010', '70000000-0000-0000-0000-000000000005', '20000000-0000-0000-0000-000000000005',
 'conversation_evaluation', 'SKIP', 0, 'InProgressRun', 'Run still processing', 'No final verdict yet', 'Wait until run completes', '{"state":"running"}', '{"raw":"pending"}', NOW() - INTERVAL 5 MINUTE);

-- quality_settings (6)
INSERT INTO quality_settings (`key`, value, updated_at) VALUES
('ai_provider', 'claude', NOW()),
('ai_model', 'claude-sonnet-4-6', NOW()),
('ai_api_key', 'sk-ant-fake-key', NOW()),
('ai_batch_mode', 'true', NOW()),
('ai_batch_size', '5', NOW()),
('ai_max_tokens', '16384', NOW());

-- core_users (3)
INSERT INTO core_users (id, email, name, created_at, updated_at) VALUES
(1, 'admin@local.dev', 'Local Admin', NOW(), NOW()),
(2, 'sale1@local.dev', 'Sale Demo 1', NOW(), NOW()),
(3, 'sale2@local.dev', 'Sale Demo 2', NOW(), NOW());

-- core_sso_tickets (5)
INSERT INTO core_sso_tickets (ticket, user_id, expires_at, used_at, created_at) VALUES
('a1b2c3d4e5f607182930aabbccddeeff00112233445566778899aabbccddeeff', 1, NOW() + INTERVAL 3 HOUR, NULL, NOW()),
('111122223333444455556666777788889999aaaabbbbccccddddeeeeffff0000', 2, NOW() + INTERVAL 2 HOUR, NULL, NOW()),
('9999888877776666555544443333222211110000aaaabbbbccccddddeeeeffff', 3, NOW() + INTERVAL 1 HOUR, NULL, NOW()),
('feedfacefeedfacefeedfacefeedfacefeedfacefeedfacefeedfacefeedface', 1, NOW() - INTERVAL 1 HOUR, NULL, NOW() - INTERVAL 2 HOUR),
('cafebabecafebabecafebabecafebabecafebabecafebabecafebabecafebabe', 2, NOW() + INTERVAL 1 HOUR, NOW() - INTERVAL 30 MINUTE, NOW() - INTERVAL 1 HOUR);
