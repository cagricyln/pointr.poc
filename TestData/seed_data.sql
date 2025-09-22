-- Test Data for pointr.poc Database
-- This file contains sample data for all tables to support development and testing

-- Clean existing data
--DELETE FROM "public"."PagePublished";
--DELETE FROM "public"."PageDrafts"; 
--DELETE FROM "public"."Pages";

-- Reset sequences (optional - uncomment if needed)
-- SELECT setval('"public"."Pages_Id_seq"', 1, false);
-- SELECT setval('"public"."PageDrafts_Id_seq"', 1, false);

-- =============================================
-- PAGES TABLE - 3 Test Records
-- =============================================

-- Pages with RowVersion values
INSERT INTO "public"."Pages" ("SiteId", "Slug", "IsArchived", "UpdatedUtc", "RowVersion") VALUES
('123e4567-e89b-12d3-a456-426614174001', 'home', false, '2024-12-21 10:00:00+00', decode('0000000000000001', 'hex')),
('123e4567-e89b-12d3-a456-426614174001', 'about-us', false, '2024-12-21 10:15:00+00', decode('0000000000000002', 'hex')),
('123e4567-e89b-12d3-a456-426614174002', 'contact', false, '2024-12-21 10:30:00+00', decode('0000000000000003', 'hex'));

-- =============================================
-- PAGE DRAFTS TABLE - 3 Test Records Per Page
-- =============================================

-- Drafts for Home Page (Page ID 1)
INSERT INTO "public"."PageDrafts" ("PageId", "DraftNumber", "Content", "CreatedUtc") VALUES
(1, 1, '<!DOCTYPE html>
<html>
<head><title>Welcome Home</title></head>
<body>
<h1>Welcome to Our Website</h1>
<p>This is the initial draft of our homepage. We provide excellent services to our customers.</p>
<p>Featured Services:</p>
<ul>
<li>Web Development</li>
<li>Digital Marketing</li>
<li>SEO Optimization</li>
</ul>
</body>
</html>', '2024-12-21 10:05:00+00'),

(1, 2, '<!DOCTYPE html>
<html>
<head><title>Welcome Home - Updated</title></head>
<body>
<h1>Welcome to Our Premium Website</h1>
<p>This is the updated version of our homepage with enhanced content.</p>
<div class="hero-section">
<h2>Your Success is Our Mission</h2>
<p>We deliver cutting-edge solutions for modern businesses.</p>
</div>
<p>Our Services:</p>
<ul>
<li>Full-Stack Web Development</li>
<li>AI-Powered Digital Marketing</li>
<li>Advanced SEO & Analytics</li>
<li>Cloud Infrastructure</li>
</ul>
</body>
</html>', '2024-12-21 11:00:00+00'),

(1, 3, '<!DOCTYPE html>
<html>
<head><title>Welcome Home - Final</title></head>
<body>
<div class="container">
<h1>Transform Your Digital Presence</h1>
<p>Experience the next generation of web solutions with our expert team.</p>
<div class="hero-banner">
<h2>Innovation Meets Excellence</h2>
<p>Join thousands of satisfied clients who trust our expertise.</p>
<button class="cta-button">Get Started Today</button>
</div>
<section class="services">
<h3>Comprehensive Solutions</h3>
<div class="service-grid">
<div>Web Development & Design</div>
<div>AI Marketing Automation</div>
<div>Performance Optimization</div>
<div>24/7 Technical Support</div>
</div>
</section>
</div>
</body>
</html>', '2024-12-21 12:00:00+00');

-- Drafts for About Us Page (Page ID 2)
INSERT INTO "public"."PageDrafts" ("PageId", "DraftNumber", "Content", "CreatedUtc") VALUES
(2, 1, '<div class="about-page">
<h1>About Our Company</h1>
<p>Founded in 2020, we are a technology company focused on delivering innovative solutions.</p>
<h2>Our Mission</h2>
<p>To empower businesses through cutting-edge technology and exceptional service.</p>
<h2>Our Team</h2>
<p>We have a team of experienced professionals dedicated to your success.</p>
</div>', '2024-12-21 10:20:00+00'),

(2, 2, '<div class="about-page-v2">
<h1>About Our Innovative Company</h1>
<p>Established in 2020, we have rapidly grown into a leading technology solutions provider.</p>
<section class="mission-section">
<h2>Our Mission & Vision</h2>
<p>To revolutionize business operations through innovative technology solutions and unparalleled customer service.</p>
<p>We envision a future where every business, regardless of size, has access to enterprise-level technology.</p>
</section>
<section class="team-section">
<h2>Meet Our Expert Team</h2>
<p>Our diverse team of 50+ professionals brings together decades of combined experience in:</p>
<ul>
<li>Software Engineering</li>
<li>Digital Strategy</li>
<li>User Experience Design</li>
<li>Data Analytics</li>
</ul>
</section>
</div>', '2024-12-21 11:30:00+00'),

(2, 3, '<div class="about-page-final">
<header class="about-hero">
<h1>Pioneering Digital Excellence Since 2020</h1>
<p>Your trusted partner in digital transformation and technological innovation.</p>
</header>
<main class="about-content">
<section class="company-story">
<h2>Our Story</h2>
<p>Born from a passion for solving complex business challenges, our company has evolved from a small startup to an industry leader in just four years.</p>
<p>We serve clients across 15 countries and have successfully delivered over 500 projects.</p>
</section>
<section class="values-section">
<h2>Core Values</h2>
<div class="values-grid">
<div class="value-item">
<h3>Innovation</h3>
<p>Constantly pushing the boundaries of what''s possible</p>
</div>
<div class="value-item">
<h3>Quality</h3>
<p>Delivering excellence in every project and interaction</p>
</div>
<div class="value-item">
<h3>Collaboration</h3>
<p>Working closely with clients as true partners</p>
</div>
</div>
</section>
</main>
</div>', '2024-12-21 13:00:00+00');

-- Drafts for Contact Page (Page ID 3)
INSERT INTO "public"."PageDrafts" ("PageId", "DraftNumber", "Content", "CreatedUtc") VALUES
(3, 1, '<div class="contact-page">
<h1>Contact Us</h1>
<p>Get in touch with our team for any inquiries or support.</p>
<div class="contact-info">
<h2>Contact Information</h2>
<p>Email: info@company.com</p>
<p>Phone: +1 (555) 123-4567</p>
<p>Address: 123 Tech Street, Silicon Valley, CA 94000</p>
</div>
<div class="contact-form">
<h2>Send us a message</h2>
<form>
<input type="text" placeholder="Your Name" />
<input type="email" placeholder="Your Email" />
<textarea placeholder="Your Message"></textarea>
<button type="submit">Send Message</button>
</form>
</div>
</div>', '2024-12-21 10:35:00+00'),

(3, 2, '<div class="contact-page-enhanced">
<header class="contact-header">
<h1>Let''s Connect and Create Something Amazing</h1>
<p>We''d love to hear about your project and discuss how we can help bring your vision to life.</p>
</header>
<div class="contact-methods">
<div class="contact-cards">
<div class="contact-card">
<h3>General Inquiries</h3>
<p>?? hello@company.com</p>
<p>?? +1 (555) 123-4567</p>
<p>? Mon-Fri, 9AM-6PM PST</p>
</div>
<div class="contact-card">
<h3>Technical Support</h3>
<p>?? support@company.com</p>
<p>?? +1 (555) 123-4568</p>
<p>? 24/7 Support Available</p>
</div>
<div class="contact-card">
<h3>Sales Team</h3>
<p>?? sales@company.com</p>
<p>?? +1 (555) 123-4569</p>
<p>? Mon-Fri, 8AM-7PM PST</p>
</div>
</div>
</div>
<div class="office-location">
<h2>Visit Our Office</h2>
<p>?? Innovation Hub, 456 Technology Drive, Suite 100<br/>
San Francisco, CA 94105</p>
</div>
</div>', '2024-12-21 12:30:00+00'),

(3, 3, '<div class="contact-page-premium">
<section class="hero-contact">
<h1>Ready to Transform Your Business?</h1>
<p>Join hundreds of successful companies who trust us with their digital journey.</p>
<div class="quick-stats">
<span>500+ Projects Delivered</span>
<span>98% Client Satisfaction</span>
<span>24/7 Global Support</span>
</div>
</section>
<section class="contact-options">
<div class="contact-grid">
<div class="contact-method primary">
<h3>?? Start Your Project</h3>
<p>Ready to begin? Let''s discuss your requirements</p>
<a href="mailto:projects@company.com" class="cta-button">projects@company.com</a>
<p>?? +1 (555) 123-PROJ</p>
</div>
<div class="contact-method">
<h3>?? Technical Consultation</h3>
<p>Need expert advice? Our architects are here to help</p>
<a href="mailto:consulting@company.com">consulting@company.com</a>
<p>?? +1 (555) 123-TECH</p>
</div>
<div class="contact-method">
<h3>?? Partnership Opportunities</h3>
<p>Interested in partnering with us?</p>
<a href="mailto:partners@company.com">partners@company.com</a>
<p>?? +1 (555) 123-PART</p>
</div>
</div>
</section>
<section class="global-offices">
<h2>Global Presence</h2>
<div class="offices-grid">
<div class="office">
<h4>???? San Francisco HQ</h4>
<p>456 Technology Drive, Suite 100<br/>San Francisco, CA 94105</p>
</div>
<div class="office">
<h4>???? London Office</h4>
<p>25 Tech Square, Level 5<br/>London, EC2A 4LT, UK</p>
</div>
<div class="office">
<h4>???? Singapore Hub</h4>
<p>1 Marina Boulevard, #28-01<br/>Singapore 018989</p>
</div>
</div>
</section>
</div>', '2024-12-21 14:00:00+00');

-- =============================================
-- PAGE PUBLISHED TABLE - 3 Test Records
-- =============================================

-- Publish the latest draft of each page
INSERT INTO "public"."PagePublished" ("PageId", "DraftId", "PublishedUtc") VALUES
(1, 3, '2024-12-21 12:05:00+00'),  -- Home page - Published Draft #3
(2, 2, '2024-12-21 11:35:00+00'),  -- About Us page - Published Draft #2 (not the latest)
(3, 3, '2024-12-21 14:05:00+00');  -- Contact page - Published Draft #3

-- =============================================
-- VERIFICATION QUERIES (optional)
-- =============================================

-- Uncomment these to verify the data was inserted correctly:

-- SELECT 'Pages Count' as Table_Info, COUNT(*) as Record_Count FROM "public"."Pages"
-- UNION ALL
-- SELECT 'PageDrafts Count', COUNT(*) FROM "public"."PageDrafts"
-- UNION ALL
-- SELECT 'PagePublished Count', COUNT(*) FROM "public"."PagePublished";

-- SELECT 
--     p."Id" as PageId,
--     p."SiteId",
--     p."Slug",
--     p."IsArchived",
--     COUNT(pd."Id") as Draft_Count,
--     CASE WHEN pp."PageId" IS NOT NULL THEN 'Published' ELSE 'Not Published' END as Status
-- FROM "public"."Pages" p
-- LEFT JOIN "public"."PageDrafts" pd ON p."Id" = pd."PageId"
-- LEFT JOIN "public"."PagePublished" pp ON p."Id" = pp."PageId"
-- GROUP BY p."Id", p."SiteId", p."Slug", p."IsArchived", pp."PageId"
-- ORDER BY p."Id";

-- Sample API Usage Examples:
-- GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages
-- GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home
-- GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home/published
-- GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home/drafts