const express = require('express');
const cors = require('cors');
const sql = require('mssql/msnodesqlv8');

const app = express();
app.use(cors());
app.use(express.json());

const dbConfig = {
    connectionString: 'Driver={SQL Server};Server=MEICHAN;Database=BaseCoreBookingMovie;Trusted_Connection=yes;'
};

let pool;

async function connectToDb() {
    if (!pool) {
        pool = new sql.ConnectionPool(dbConfig);
        await pool.connect();
    }
    return pool;
}

app.get('/api/promotions', async (req, res) => {
    try {
        const pool = await connectToDb();
        const activeOnly = req.query.activeOnly !== 'false'; // default is true
        
        let query = 'SELECT * FROM promotions';
        if (activeOnly) {
            query += " WHERE is_active = 1 AND valid_from <= GETUTCDATE() AND valid_to >= GETUTCDATE()";
        }
        query += ' ORDER BY valid_from DESC';

        const result = await pool.request().query(query);
        
        const mapped = result.recordset.map(r => ({
            id: r.promo_id,
            promoId: r.promo_id,
            promoCode: r.promo_code,
            description: r.description,
            discountType: r.discount_type,
            discountValue: r.discount_value,
            minOrderAmt: r.min_order_amt,
            maxDiscount: r.max_discount,
            totalUses: r.total_uses,
            usageLimit: r.usage_limit,
            perUserLimit: r.per_user_limit,
            validFrom: r.valid_from,
            validTo: r.valid_to,
            isActive: r.is_active
        }));

        res.json(mapped);
    } catch (err) {
        console.error(err);
        res.status(500).json({ error: err.message });
    }
});

app.get('/api/promotions/:code', async (req, res) => {
    try {
        const pool = await connectToDb();
        const code = req.params.code;
        const result = await pool.request()
            .input('code', sql.NVarChar, code)
            .query('SELECT * FROM promotions WHERE promo_code = @code');
            
        if (result.recordset.length === 0) {
            return res.status(404).json({ message: "Promotion not found" });
        }
        
        const r = result.recordset[0];
        const promotion = {
            id: r.promo_id,
            promoId: r.promo_id,
            promoCode: r.promo_code,
            description: r.description,
            discountType: r.discount_type,
            discountValue: r.discount_value,
            minOrderAmt: r.min_order_amt,
            maxDiscount: r.max_discount,
            totalUses: r.total_uses,
            usageLimit: r.usage_limit,
            perUserLimit: r.per_user_limit,
            validFrom: r.valid_from,
            validTo: r.valid_to,
            isActive: r.is_active
        };

        res.json(promotion);
    } catch (err) {
        console.error(err);
        res.status(500).json({ error: err.message });
    }
});

app.post('/api/promotions', async (req, res) => {
    try {
        const pool = await connectToDb();
        const dto = req.body;
        
        const result = await pool.request()
            .input('promoCode', dto.promoCode)
            .input('description', dto.description || null)
            .input('discountType', dto.discountType || 'percent')
            .input('discountValue', dto.discountValue || 0)
            .input('minOrderAmt', dto.minOrderAmt || 0)
            .input('maxDiscount', dto.maxDiscount || null)
            .input('usageLimit', dto.usageLimit || null)
            .input('perUserLimit', dto.perUserLimit || 1)
            .input('validFrom', dto.validFrom)
            .input('validTo', dto.validTo)
            .input('isActive', dto.isActive !== undefined ? dto.isActive : true)
            .query(`
                INSERT INTO promotions (
                    promo_code, description, discount_type, discount_value, min_order_amt,
                    max_discount, total_uses, usage_limit, per_user_limit, valid_from, valid_to, is_active
                ) 
                OUTPUT INSERTED.*
                VALUES (
                    @promoCode, @description, @discountType, @discountValue, @minOrderAmt,
                    @maxDiscount, 0, @usageLimit, @perUserLimit, @validFrom, @validTo, @isActive
                )
            `);
            
        const r = result.recordset[0];
        const promotion = {
            id: r.promo_id,
            promoId: r.promo_id,
            promoCode: r.promo_code,
            description: r.description,
            discountType: r.discount_type,
            discountValue: r.discount_value,
            minOrderAmt: r.min_order_amt,
            maxDiscount: r.max_discount,
            totalUses: r.total_uses,
            usageLimit: r.usage_limit,
            perUserLimit: r.per_user_limit,
            validFrom: r.valid_from,
            validTo: r.valid_to,
            isActive: r.is_active
        };

        res.json(promotion);
    } catch (err) {
        console.error(err);
        res.status(500).json({ error: err.message });
    }
});

const PORT = 5005;
app.listen(PORT, () => {
    console.log(`Promotion Node.js API running on port ${PORT}`);
});
